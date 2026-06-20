import { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { getCatalogItemById } from '../apis/catalogApi';
import type { ICatalogItem } from '../interfaces/ICatalogItem';
import { formatUtcToLocal, formatCategory, isAuctionActive } from '../utils/tokenUtils';
import { useAuth } from '../context/AuthContext';
import '../styles/catalogItem.css';

export default function CatalogItemPage() {
  const { itemId } = useParams<{ itemId: string }>();
  const navigate = useNavigate();
  const { user } = useAuth();

  const [item, setItem] = useState<ICatalogItem | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [, setTick] = useState(0);

  useEffect(() => {
    if (!itemId) return;
    getCatalogItemById(itemId)
      .then(setItem)
      .catch(() => setError('Item not found.'))
      .finally(() => setLoading(false));
  }, [itemId]);

  // Re-evaluate active status every 10 seconds
  useEffect(() => {
    const id = setInterval(() => setTick((t) => t + 1), 10_000);
    return () => clearInterval(id);
  }, []);

  if (loading) return <div className="catalog-item-page"><p style={{ color: 'var(--text-muted)' }}>Loading…</p></div>;
  if (error || !item) return <div className="catalog-item-page"><p className="error-text">{error || 'Item not found.'}</p></div>;

  const active = isAuctionActive(item.startTime, item.endTime);
  const ended = new Date(item.endTime.endsWith('Z') ? item.endTime : item.endTime + 'Z') < new Date();
  const notStarted = new Date(item.startTime.endsWith('Z') ? item.startTime : item.startTime + 'Z') > new Date();

  function handleJoin() {
    if (!user) {
      navigate('/login');
      return;
    }
    navigate(`/live-auction/${item!.id}`);
  }

  return (
    <div className="catalog-item-page">
      <button className="catalog-item-back" onClick={() => navigate('/catalog')}>
        ← Back to catalog
      </button>

      <div className="catalog-item-panel">
        <h1>{item.itemName}</h1>
        <span className="catalog-item-category">{formatCategory(item.category)}</span>

        <div className="catalog-item-details">
          <div className="catalog-item-detail-row">
            <span className="detail-label">Starting bid</span>
            <span className="detail-value bid-amount">${item.startingBid.toLocaleString()}</span>
          </div>

          {item.winningBid != null && (
            <div className="catalog-item-detail-row">
              <span className="detail-label">Winning bid</span>
              <span className="detail-value bid-amount">${item.winningBid.toLocaleString()}</span>
            </div>
          )}

          <div className="catalog-item-detail-row">
            <span className="detail-label">Host</span>
            <span className="detail-value">{item.hostName}</span>
          </div>

          <div className="catalog-item-detail-row">
            <span className="detail-label">Duration</span>
            <span className="detail-value">{item.duration} minute{item.duration !== 1 ? 's' : ''}</span>
          </div>

          <div className="catalog-item-detail-row">
            <span className="detail-label">Start time</span>
            <span className="detail-value">{formatUtcToLocal(item.startTime)}</span>
          </div>

          <div className="catalog-item-detail-row">
            <span className="detail-label">End time</span>
            <span className="detail-value">{formatUtcToLocal(item.endTime)}</span>
          </div>

          {item.winnerId && (
            <div className="catalog-item-detail-row">
              <span className="detail-label">Winner</span>
              <span className="detail-value">{item.winnerId}</span>
            </div>
          )}
        </div>

        <div className="catalog-item-actions">
          <button
            className="btn-primary"
            disabled={!active}
            onClick={handleJoin}
          >
            Join auction room
          </button>

          {active && (
            <span className="catalog-item-status active">Live now</span>
          )}
          {notStarted && (
            <span className="catalog-item-status">
              Starts {formatUtcToLocal(item.startTime)}
            </span>
          )}
          {ended && (
            <span className="catalog-item-status ended">Auction ended</span>
          )}
        </div>
      </div>
    </div>
  );
}
