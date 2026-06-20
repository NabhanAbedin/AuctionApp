import { useEffect, useRef, useState, useCallback } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { HubConnection } from '@microsoft/signalr';
import { useAuth } from '../context/AuthContext';
import { createAuctionConnection } from '../apis/liveAuctionsApi';
import { getCatalogItemById } from '../apis/catalogApi';
import type { ICatalogItem } from '../interfaces/ICatalogItem';
import type {
  IJoinedRoomPayload,
  IBidPlacedPayload,
  IMessageReceivedPayload,
} from '../interfaces/ILiveAuction';
import { formatUtcToLocal, formatTime, formatCategory } from '../utils/tokenUtils';
import '../styles/liveAuction.css';

interface ChatMessage {
  id: string;
  userId: string;
  username: string;
  content: string;
  timestamp: string;
  mine: boolean;
}

export default function LiveAuctionPage() {
  const { bidId } = useParams<{ bidId: string }>();
  const navigate = useNavigate();
  const { user } = useAuth();

  // Guard: must be logged in
  useEffect(() => {
    if (!user) navigate('/login', { replace: true });
  }, [user, navigate]);

  const connectionRef = useRef<HubConnection | null>(null);

  const [catalogItem, setCatalogItem] = useState<ICatalogItem | null>(null);
  const [connected, setConnected] = useState(false);
  const [connectError, setConnectError] = useState('');

  const [serverTime, setServerTime] = useState<string | null>(null);
  const [currentBid, setCurrentBid] = useState<number | null>(null);

  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [chatInput, setChatInput] = useState('');

  // Bid modal
  const [bidModalOpen, setBidModalOpen] = useState(false);
  const [bidInput, setBidInput] = useState('');
  const [bidValidationMsg, setBidValidationMsg] = useState('');

  // Error toast
  const [errorToast, setErrorToast] = useState('');
  const toastTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const chatEndRef = useRef<HTMLDivElement>(null);

  function showToast(msg: string) {
    setErrorToast(msg);
    if (toastTimer.current) clearTimeout(toastTimer.current);
    toastTimer.current = setTimeout(() => setErrorToast(''), 4000);
  }

  const setupConnection = useCallback(async () => {
    if (!user || !bidId) return;

    const conn = createAuctionConnection(user.token);
    connectionRef.current = conn;

    conn.on('joinedRoom', (payload: IJoinedRoomPayload) => {
      setServerTime(payload.serverTime);
      setCurrentBid(payload.currentBid);
      setConnected(true);
    });

    conn.on('bidPlaced', (payload: IBidPlacedPayload) => {
      setCurrentBid(payload.amount);
    });

    conn.on('messageRecieved', (payload: IMessageReceivedPayload) => {
      setMessages((prev) => [
        ...prev,
        {
          id: `${payload.userId}-${payload.timestamp}`,
          userId: payload.userId,
          username: payload.username,
          content: payload.content,
          timestamp: payload.timestamp,
          mine: payload.userId === user.userId,
        },
      ]);
    });

    conn.on('error', (msg: string) => {
      showToast(msg);
    });

    try {
      await conn.start();
      await conn.invoke('JoinRoom', bidId);
    } catch {
      setConnectError('Could not connect to auction. The auction may not be active yet.');
    }
  }, [user, bidId]);

  useEffect(() => {
    // Fetch catalog item and connect simultaneously
    const catalogPromise = bidId ? getCatalogItemById(bidId) : Promise.reject('No id');
    const connectPromise = setupConnection();

    Promise.all([catalogPromise, connectPromise])
      .then(([item]) => setCatalogItem(item))
      .catch(() => {
        // catalog fetch error handled separately below
      });

    // If catalog promise resolves alone
    catalogPromise.then(setCatalogItem).catch(() => {});

    return () => {
      connectionRef.current?.stop();
    };
  }, [bidId, setupConnection]);

  // Scroll chat to bottom on new message
  useEffect(() => {
    chatEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages]);

  async function handleSendMessage() {
    const trimmed = chatInput.trim();
    if (!trimmed || !connectionRef.current || !bidId) return;
    setChatInput('');
    try {
      await connectionRef.current.invoke('SendMessage', bidId, trimmed);
    } catch {
      showToast('Failed to send message.');
    }
  }

  function openBidModal() {
    setBidInput('');
    setBidValidationMsg('');
    setBidModalOpen(true);
  }

  async function handlePlaceBid() {
    const amount = parseInt(bidInput, 10);
    if (isNaN(amount) || amount <= (currentBid ?? 0)) {
      setBidValidationMsg('Place a bid higher than the current highest bid.');
      return;
    }
    setBidModalOpen(false);
    try {
      await connectionRef.current?.invoke('PlaceBid', bidId, amount);
    } catch {
      showToast('Failed to place bid.');
    }
  }

  if (!user) return null;

  return (
    <div className="live-auction-page">
      {/* ── Left panel ── */}
      <div className="auction-left">
        {connectError ? (
          <div style={{ textAlign: 'center' }}>
            <p className="error-text">{connectError}</p>
            <button className="btn-ghost" style={{ marginTop: 16 }} onClick={() => navigate(-1)}>
              Go back
            </button>
          </div>
        ) : !connected ? (
          <p className="auction-connecting">Connecting to auction…</p>
        ) : (
          <div className="auction-item-info">
            {catalogItem && (
              <>
                <span className="auction-category-badge">{formatCategory(catalogItem.category)}</span>
                <h1 className="auction-item-name">{catalogItem.itemName}</h1>
                <div className="auction-meta">
                  <div className="auction-meta-row">
                    <span className="auction-meta-label">Host</span>
                    <span className="auction-meta-value">{catalogItem.hostName}</span>
                  </div>
                  <div className="auction-meta-row">
                    <span className="auction-meta-label">Ends</span>
                    <span className="auction-meta-value">{formatUtcToLocal(catalogItem.endTime)}</span>
                  </div>
                </div>
              </>
            )}

            <div className="auction-current-bid">
              <span className="auction-bid-label">Current highest bid</span>
              <span className="auction-bid-amount">
                ${(currentBid ?? 0).toLocaleString()}
              </span>
              {serverTime && (
                <span className="auction-server-time">
                  Server time: {formatTime(serverTime)}
                </span>
              )}
            </div>

            <button
              className="btn-primary"
              onClick={openBidModal}
              disabled={!connected}
            >
              Place bid
            </button>
          </div>
        )}
      </div>

      {/* ── Right panel (chat) ── */}
      <div className="auction-right">
        <div className="chat-header">Live Chat</div>

        <div className="chat-messages">
          {messages.map((msg) => (
            <div key={msg.id} className={`chat-message ${msg.mine ? 'mine' : 'theirs'}`}>
              <div className="chat-bubble">{msg.content}</div>
              <span className="chat-meta">
                {msg.mine ? 'Me' : msg.username} · {formatTime(msg.timestamp)}
              </span>
            </div>
          ))}
          <div ref={chatEndRef} />
        </div>

        <div className="chat-input-area">
          <input
            type="text"
            placeholder="Send a message…"
            value={chatInput}
            maxLength={150}
            onChange={(e) => setChatInput(e.target.value)}
            onKeyDown={(e) => e.key === 'Enter' && handleSendMessage()}
            disabled={!connected}
          />
          <button className="chat-send-btn" onClick={handleSendMessage} disabled={!connected}>
            ↑
          </button>
        </div>
      </div>

      {/* ── Bid modal ── */}
      {bidModalOpen && (
        <div className="modal-overlay" onClick={() => setBidModalOpen(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h2>Place a bid</h2>
            <p className="modal-hint">
              Current bid: <strong>${(currentBid ?? 0).toLocaleString()}</strong>. Enter a higher amount.
            </p>
            <div className="field">
              <label htmlFor="bid-amount">Your bid ($)</label>
              <input
                id="bid-amount"
                type="number"
                min={1}
                value={bidInput}
                onChange={(e) => {
                  setBidInput(e.target.value);
                  setBidValidationMsg('');
                }}
                autoFocus
                onKeyDown={(e) => e.key === 'Enter' && handlePlaceBid()}
              />
            </div>
            {bidValidationMsg && <p className="error-text">{bidValidationMsg}</p>}
            <div className="modal-actions">
              <button className="btn-ghost" onClick={() => setBidModalOpen(false)}>
                Cancel
              </button>
              <button className="btn-primary" onClick={handlePlaceBid}>
                Confirm bid
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ── Error toast ── */}
      {errorToast && <div className="error-toast">{errorToast}</div>}
    </div>
  );
}
