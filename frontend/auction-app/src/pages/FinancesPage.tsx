import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { getFinances, updateFinances } from '../apis/financesApi';
import type { GetFinancesDto } from '../DTOs/FinancesDTOs';
import { formatUtcToLocal } from '../utils/tokenUtils';
import '../styles/finances.css';

const DEPOSIT_OPTIONS = [25, 50, 100, 500];

export default function FinancesPage() {
  const { user } = useAuth();
  const navigate = useNavigate();

  const [finances, setFinances] = useState<GetFinancesDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [feedback, setFeedback] = useState<{ msg: string; type: 'success' | 'error' } | null>(null);
  const [actionLoading, setActionLoading] = useState(false);

  const [withdrawAmount, setWithdrawAmount] = useState('');

  useEffect(() => {
    if (!user) {
      navigate('/login', { replace: true });
      return;
    }
    loadFinances();
  }, [user]);

  async function loadFinances() {
    if (!user) return;
    setLoading(true);
    try {
      const data = await getFinances(user.token);
      setFinances(data);
    } catch {
      setFeedback({ msg: 'Failed to load balance.', type: 'error' });
    } finally {
      setLoading(false);
    }
  }

  function showFeedback(msg: string, type: 'success' | 'error') {
    setFeedback({ msg, type });
    setTimeout(() => setFeedback(null), 3500);
  }

  async function handleDeposit(amount: number) {
    if (!user || actionLoading) return;
    setActionLoading(true);
    try {
      await updateFinances({ amount, isIncrementing: true }, user.token);
      await loadFinances();
      showFeedback(`+$${amount} added to your balance.`, 'success');
    } catch (err: unknown) {
      showFeedback(err instanceof Error ? err.message : 'Deposit failed.', 'error');
    } finally {
      setActionLoading(false);
    }
  }

  async function handleWithdraw(e: FormEvent) {
    e.preventDefault();
    if (!user || actionLoading) return;
    const amount = parseInt(withdrawAmount, 10);
    if (isNaN(amount) || amount <= 0) {
      showFeedback('Enter a valid amount to withdraw.', 'error');
      return;
    }
    setActionLoading(true);
    try {
      await updateFinances({ amount, isIncrementing: false }, user.token);
      await loadFinances();
      setWithdrawAmount('');
      showFeedback(`-$${amount} withdrawn from your balance.`, 'success');
    } catch (err: unknown) {
      showFeedback(err instanceof Error ? err.message : 'Withdrawal failed.', 'error');
    } finally {
      setActionLoading(false);
    }
  }

  if (!user) return null;

  return (
    <div className="finances-page">
      <p className="finances-welcome">
        Welcome, <span>{user.username}</span>
      </p>

      {/* Balance card */}
      {loading ? (
        <div className="finances-balance-card">
          <span className="finances-balance-label">Current balance</span>
          <span className="finances-balance-amount">Loading…</span>
        </div>
      ) : finances ? (
        <div className="finances-balance-card">
          <span className="finances-balance-label">Current balance</span>
          <span className="finances-balance-amount">${finances.balance.toLocaleString()}</span>
          {finances.updatedAt && (
            <span className="finances-balance-updated">
              Last updated {formatUtcToLocal(finances.updatedAt)}
            </span>
          )}
        </div>
      ) : null}

      {/* Deposit */}
      <div className="finances-section">
        <h2>Add funds</h2>
        <div className="deposit-options">
          {DEPOSIT_OPTIONS.map((amt) => (
            <button
              key={amt}
              className="deposit-option"
              onClick={() => handleDeposit(amt)}
              disabled={actionLoading}
            >
              +${amt}
            </button>
          ))}
        </div>
        {feedback && (
          <p className={`finances-feedback ${feedback.type}`}>{feedback.msg}</p>
        )}
      </div>

      {/* Withdraw */}
      <div className="finances-section">
        <h2>Withdraw funds</h2>
        <form onSubmit={handleWithdraw}>
          <div className="withdraw-row">
            <div className="field">
              <label htmlFor="withdraw-amount">Amount ($)</label>
              <input
                id="withdraw-amount"
                type="number"
                min={1}
                value={withdrawAmount}
                onChange={(e) => setWithdrawAmount(e.target.value)}
                placeholder="Enter amount"
              />
            </div>
            <button
              type="submit"
              className="btn-primary"
              disabled={actionLoading || !withdrawAmount}
            >
              Withdraw
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
