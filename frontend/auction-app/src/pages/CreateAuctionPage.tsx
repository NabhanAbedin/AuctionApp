import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { createCatalogItem } from '../apis/catalogApi';
import type { Category } from '../interfaces/ICatalogItem';
import type { CatalogCreateDto } from '../DTOs/CatalogDTOs';
import { formatCategory } from '../utils/tokenUtils';
import '../styles/createAuction.css';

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

export default function CreateAuctionPage() {
  const { user } = useAuth();
  const navigate = useNavigate();

  if (!user) {
    navigate('/login', { replace: true });
    return null;
  }

  const [itemName, setItemName] = useState('');
  const [startingBid, setStartingBid] = useState('');
  const [category, setCategory] = useState<Category | ''>('');
  const [startTime, setStartTime] = useState('');
  const [duration, setDuration] = useState('5');
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [loading, setLoading] = useState(false);
  const [submitError, setSubmitError] = useState('');

  function validate(): boolean {
    const next: Record<string, string> = {};

    if (!itemName.trim()) next.itemName = 'Item name is required.';
    if (!startingBid || isNaN(Number(startingBid)) || Number(startingBid) <= 0)
      next.startingBid = 'Enter a valid starting bid.';
    if (!category) next.category = 'Category is required.';
    if (!startTime) next.startTime = 'Start time is required.';
    if (new Date(startTime) <= new Date()) next.startTime = 'Start time must be in the future.';

    const dur = Number(duration);
    if (!duration || isNaN(dur) || dur < 1 || dur > 120)
      next.duration = 'Duration must be between 1 and 120 minutes.';

    setErrors(next);
    return Object.keys(next).length === 0;
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setSubmitError('');
    if (!user) return;
    if (!validate()) return;

    const dto: CatalogCreateDto = {
      itemName: itemName.trim(),
      startingBid: Number(startingBid),
      category: category as Category,
      startTime: new Date(startTime).toISOString(),
      duration: Number(duration),
    };

    setLoading(true);
    try {
      await createCatalogItem(dto, user.token);
      navigate('/catalog');
    } catch (err: unknown) {
      setSubmitError(err instanceof Error ? err.message : 'Failed to create auction.');
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="create-auction-page">
      <h1>Create auction</h1>

      <form className="create-auction-form" onSubmit={handleSubmit} noValidate>
        <div className="field">
          <label htmlFor="itemName">Item name</label>
          <input
            id="itemName"
            type="text"
            value={itemName}
            onChange={(e) => setItemName(e.target.value)}
            placeholder="What are you selling?"
          />
          {errors.itemName && <span className="error-text">{errors.itemName}</span>}
        </div>

        <div className="field">
          <label htmlFor="startingBid">Starting bid ($)</label>
          <input
            id="startingBid"
            type="number"
            min={1}
            value={startingBid}
            onChange={(e) => setStartingBid(e.target.value)}
            placeholder="0"
          />
          {errors.startingBid && <span className="error-text">{errors.startingBid}</span>}
        </div>

        <div className="field">
          <label htmlFor="category">Category</label>
          <select
            id="category"
            value={category}
            onChange={(e) => setCategory(e.target.value as Category)}
          >
            <option value="">Select a category</option>
            {CATEGORIES.map((c) => (
              <option key={c} value={c}>
                {formatCategory(c)}
              </option>
            ))}
          </select>
          {errors.category && <span className="error-text">{errors.category}</span>}
        </div>

        <div className="field">
          <label htmlFor="startTime">Start time</label>
          <input
            id="startTime"
            type="datetime-local"
            value={startTime}
            onChange={(e) => setStartTime(e.target.value)}
          />
          {errors.startTime && <span className="error-text">{errors.startTime}</span>}
        </div>

        <div className="field">
          <label htmlFor="duration">Duration (minutes)</label>
          <input
            id="duration"
            type="number"
            min={1}
            max={120}
            value={duration}
            onChange={(e) => setDuration(e.target.value)}
          />
          <span className="create-auction-hint">Between 1 and 120 minutes. Defaults to 5.</span>
          {errors.duration && <span className="error-text">{errors.duration}</span>}
        </div>

        {submitError && <p className="error-text">{submitError}</p>}

        <button type="submit" className="btn-primary" disabled={loading}>
          {loading ? 'Creating…' : 'Create auction'}
        </button>
      </form>
    </div>
  );
}
