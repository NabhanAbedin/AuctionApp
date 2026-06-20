import { useState, useEffect, useCallback } from 'react';
import { useNavigate } from 'react-router-dom';
import { searchCatalog } from '../apis/catalogApi';
import type { ICatalogItem, Category } from '../interfaces/ICatalogItem';
import type { PagedCatalogResult } from '../DTOs/CatalogDTOs';
import { formatUtcToLocal, formatCategory } from '../utils/tokenUtils';
import '../styles/catalog.css';

const CATEGORIES: Category[] = [
  'ELECTRONICS',
  'FASHION_ACCESSORIES',
  'HOME_GARDEN',
  'ART_ANTIQUES',
  'COLLECTIBLES_MEMORABILIA',
  'JEWELRY_WATCHES',
  'VEHICLES_AUTO',
  'SPORTS_MEMORABILIA',
  'TOYS_HOBBIES',
  'BOOKS_MEDIA',
  'TICKETS_EXPERIENCES',
  'INDUSTRIAL_EQUIPMENT',
];

const PAGE_SIZE = 20;

export default function CatalogPage() {
  const navigate = useNavigate();

  const [result, setResult] = useState<PagedCatalogResult | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  // filter state
  const [titleInput, setTitleInput] = useState('');
  const [categoryInput, setCategoryInput] = useState<Category | ''>('');
  const [startTimeInput, setStartTimeInput] = useState('');
  const [page, setPage] = useState(1);

  // applied filters (only update when user hits Search)
  const [appliedTitle, setAppliedTitle] = useState('');
  const [appliedCategory, setAppliedCategory] = useState<Category | ''>('');
  const [appliedStartTime, setAppliedStartTime] = useState('');

  const fetchCatalog = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await searchCatalog({
        title: appliedTitle || undefined,
        category: appliedCategory || undefined,
        startTime: appliedStartTime || undefined,
        page,
        pageSize: PAGE_SIZE,
      });
      setResult(data);
    } catch {
      setError('Failed to load catalog. Please try again.');
    } finally {
      setLoading(false);
    }
  }, [appliedTitle, appliedCategory, appliedStartTime, page]);

  useEffect(() => {
    fetchCatalog();
  }, [fetchCatalog]);

  function handleSearch() {
    setAppliedTitle(titleInput);
    setAppliedCategory(categoryInput);
    setAppliedStartTime(startTimeInput);
    setPage(1);
  }

  function handleClear() {
    setTitleInput('');
    setCategoryInput('');
    setStartTimeInput('');
    setAppliedTitle('');
    setAppliedCategory('');
    setAppliedStartTime('');
    setPage(1);
  }

  const totalPages = result ? Math.ceil(result.total / PAGE_SIZE) : 1;

  return (
    <div className="page">
      <div className="catalog-header">
        <h1>Auction Catalog</h1>
      </div>

      {/* Filters */}
      <div className="catalog-filters">
        <div className="field">
          <label>Search</label>
          <input
            type="text"
            placeholder="Item name…"
            value={titleInput}
            onChange={(e) => setTitleInput(e.target.value)}
            onKeyDown={(e) => e.key === 'Enter' && handleSearch()}
          />
        </div>
        <div className="field">
          <label>Category</label>
          <select
            value={categoryInput}
            onChange={(e) => setCategoryInput(e.target.value as Category | '')}
          >
            <option value="">All categories</option>
            {CATEGORIES.map((c) => (
              <option key={c} value={c}>
                {formatCategory(c)}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label>Start after</label>
          <input
            type="datetime-local"
            value={startTimeInput}
            onChange={(e) => setStartTimeInput(e.target.value)}
          />
        </div>
        <div style={{ display: 'flex', gap: '8px' }}>
          <button className="btn-primary" onClick={handleSearch}>
            Search
          </button>
          <button className="btn-ghost" onClick={handleClear}>
            Clear
          </button>
        </div>
      </div>

      {/* Content */}
      {loading && <p className="catalog-empty">Loading…</p>}
      {error && <p className="catalog-empty error-text">{error}</p>}

      {!loading && !error && result && (
        <>
          {result.items.length === 0 ? (
            <p className="catalog-empty">No items found.</p>
          ) : (
            <div className="catalog-grid">
              {result.items.map((item: ICatalogItem) => (
                <CatalogCard
                  key={item.id}
                  item={item}
                  onClick={() => navigate(`/catalog/${item.id}`)}
                />
              ))}
            </div>
          )}

          {totalPages > 1 && (
            <div className="pagination">
              <button
                className="btn-ghost"
                onClick={() => setPage((p) => Math.max(1, p - 1))}
                disabled={page === 1}
              >
                ← Prev
              </button>
              <span className="pagination-info">
                Page {page} of {totalPages} &nbsp;·&nbsp; {result.total} items
              </span>
              <button
                className="btn-ghost"
                onClick={() => setPage((p) => Math.min(totalPages, p + 1))}
                disabled={page === totalPages}
              >
                Next →
              </button>
            </div>
          )}
        </>
      )}
    </div>
  );
}

function CatalogCard({ item, onClick }: { item: ICatalogItem; onClick: () => void }) {
  return (
    <div className="item-card" onClick={onClick} role="button" tabIndex={0}
      onKeyDown={(e) => e.key === 'Enter' && onClick()}>
      <span className="item-card-category">{formatCategory(item.category)}</span>
      <p className="item-card-name">{item.itemName}</p>
      <p className="item-card-bid">
        ${item.startingBid.toLocaleString()}
        <span>starting bid</span>
      </p>
      <p className="item-card-time">Starts {formatUtcToLocal(item.startTime)}</p>
    </div>
  );
}
