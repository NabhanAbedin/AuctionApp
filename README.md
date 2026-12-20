# Live Auctions Microservices

A real-time auction platform rebuilt from a JavaScript/Express monolith into a C#/ASP.NET Core microservices architecture. Users post items for timed auctions, join bidding rooms, and place live bids while chatting with other participants, all over websockets.

This is a portfolio/learning project, not a real product. It does not handle real money. The goal was to show that I can design and reason about distributed systems, including their failure modes and tradeoffs, not because microservices were the right call for an app this size. (They weren't, for reasons the closing note explains.)

## Technologies

- **Backend:** C#, ASP.NET Core, Entity Framework Core
- **Real-time:** SignalR: Websocket Library
- **Database:** PostgreSQL, one isolated database per service
- **Messaging:** RabbitMQ
- **Scheduling:** Quartz.NET for background jobs
- **Reverse proxy:** NGINX (local development)
- **Containers:** Docker + Docker Compose for local orchestration
- **Cloud:** AWS: EC2, RDS, Amazon MQ, API Gateway
- **Frontend:** React + TypeScript

## Microservice Design

Four services, each owning a single business domain and its own database:

| Service | Responsibility |
|---|---|
| Auth | Registration, login, JWT issuance. BCrypt password hashing. |
| Finances | User balances. Deposits, withdrawals, post-auction settlement. |
| Catalog | Auction item listings. Create, browse, delete. |
| Live Auctions | Websocket bidding rooms, in-room messaging, bid state. |

Because each service owns its own database, there are no cross-service foreign keys. Each service keeps redundant copies of the data it needs (e.g. Live Auctions stores its own copy of catalog item info). Consistency between services is reached asynchronously via RabbitMQ events.
        <img width="688" height="734" alt="Screenshot 2026-06-29 at 11 28 43 AM" src="https://github.com/user-attachments/assets/716eed97-de65-4976-88a9-49a254b4660d" />


**Message broker topology:** three exchanges, four queues.

- `users` exchange → `users.finances` queue. Auth publishes new user, Finances consumes to create a balance row.
- `winners` exchange → `winners.finances` and `winners.catalogs` queues. Live Auctions publishes when an auction ends; Finances debits the winner and credits the host, Catalog updates the item's winner and final price.
- `catalog-items` exchange → `catalog-items.live-auctions` queue. Catalog publishes new items, Live Auctions stores its local copy.

**One synchronous call.** When a user places a bid, Live Auctions makes a synchronous HTTP call to Finances to verify the bidder has sufficient balance. Duplicating balance data was rejected because even a few seconds of staleness could let a user successfully bid more than they actually have. The tradeoff is tighter coupling between two services that microservices would normally keep apart.

## Cloud Infrastructure (AWS)

Hosted in a single VPC in `us-east-1`, using a two-tier subnet design.

- **Application tier (public subnets, x4):** one EC2 `t3.micro` per service, each running its service in Docker. EBS GP3 storage, 10 GB per instance.
- **Database tier (private subnets, x4):** one RDS PostgreSQL `t3.micro` per service, 20 GB GP3 storage, single-AZ.
- **Messaging:** Amazon MQ (RabbitMQ engine), `mq.t3.micro`, single-instance broker, private subnet.
- **API Gateway:** sits in front of Auth, Catalog, and Finances. Provides rate limiting and a single entry point for REST clients. Live Auctions is excluded because API Gateway doesn't natively support persistent websocket connections, so the frontend connects to it directly.

**Conscious tradeoffs:**

- No load balancer, no auto-scaling, meaningone instance per service. If any service goes down, that part of the app is unavailable until manually dealt with leading to poor high availability in this case.
- Public subnets for the application tier instead of private subnets behind an ALB.
- Single-AZ RDS, meaning no automatic failover.
- Single-instance Amazon MQ broker rather than a cluster.
<img width="816" height="787" alt="Screenshot 2026-06-29 at 11 29 24 AM" src="https://github.com/user-attachments/assets/9dcf5f95-cba3-4ca1-8ae6-7b224668c909" />



## Auction Lifecycle and Quartz

Because services own separate databases, ending an auction has to propagate state to two other services without losing consistency. This is handled by Quartz background jobs in the Live Auctions service.

### Placing a bid (real-time path)

1. Client opens a websocket connection via SignalR to Live Auctions and joins the room for a specific item ID.
2. Client invokes `PlaceBid` with an amount.
3. Server validates: item exists, user is authenticated, auction is open (UTC server time, not client time, prevents client manual time changes).
4. Live Auctions makes a synchronous HTTP call to Finances to fetch the user's current balance. If insufficient, reject.
5. Live Auctions opens a DB transaction with **row-level locking** on the auction record. This prevents two concurrent bids from both winning.
6. If the bid exceeds the locked record's current high bid, update and commit. Otherwise reject.
7. On success, broadcast the new high bid to every client in the room.

Step 7 only fires *after* the DB commit. That adds latency, but guarantees clients never see a bid that didn't actually persist.
<img width="1047" height="682" alt="Screenshot 2026-06-29 at 11 28 54 AM" src="https://github.com/user-attachments/assets/71a9f464-4768-4e71-aa79-681ccbfe3de2" />



### Settling an auction (Quartz path)

Two Quartz jobs run on the Live Auctions service.

**Settlement job: every 10 minutes:**

- Query for auctions where `end_time` has passed by at least 10 minutes (buffer so a freshly-ended auction isn't half-processed mid-job).
- For each settled auction:
  - Publish to the `winners` exchange. Both Finances and Catalog have queues bound to it.
  - Finances applies a DB transaction: debit the winner's balance by the winning amount, credit the host. All-or-nothing.
  - Catalog updates its local copy of the item with `WinnerId` and `WinningBid`. From the user's perspective, this is when the auction is "officially over."
 <img width="782" height="768" alt="Screenshot 2026-06-29 at 11 29 11 AM" src="https://github.com/user-attachments/assets/115bcae8-14f8-460d-90d9-cb8d7e1504fb" />

**Cleanup job:**

- Deletes auction records and messages from the Live Auctions DB once the auction is fully settled.
- Keeps the DB bounded so it doesn't have to scale up over time.

### Known gaps

- **Stale connection identity.** SignalR connections are validated once at connect time. A revoked JWT on a long-lived connection still works.
- **In-flight inconsistency window.** Between auction end and Quartz settlement, a winner's balance hasn't been debited yet. They could place a new bid as if they hadn't just spent that money. Fix: when validating balance, also subtract the sum of any unsettled won auctions.
- **No outbox pattern.** If a service's DB commit succeeds but the RabbitMQ publish fails (process crash, broker outage), the event is lost. A transactional outbox would fix this.
- **No idempotent consumers, no DLQ.** RabbitMQ delivers at-least-once. Duplicate or poison messages aren't yet handled.
- **Polling instead of scheduled publish.** Quartz fires every 10 minutes regardless. A delayed-message exchange or a per-auction scheduled event would be more responsive and eliminate the inconsistency window.

## Local Development

```bash
docker compose up
```

Brings up all four services, their databases, RabbitMQ, NGINX, and the frontend.

## Closing Note

This was built to demonstrate distributed-systems thinking, not because the app needed it. For an auction platform at this scale, a monolithic deployment with one EC2, one RDS, and ACID transactions would be cheaper, more available, and easier to work with. Microservices become the right choice when business domains have separate teams and independent deployment needs and neither of which applies here.

## Full Details
If you are interested in seeing a more in depth analysis of this application, I have included a full documentation that includes diagrams that help visualize this app. 
https://docs.google.com/document/d/1QUlmSdowsJAyO0FTST2fgTMduAKZ_L9q039lZqg7cWo/edit?usp=sharing
