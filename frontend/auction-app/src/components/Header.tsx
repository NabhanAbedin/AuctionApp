import { NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import '../styles/header.css';

export default function Header() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  function handleLogout() {
    logout();
    navigate('/login');
  }

  return (
    <header className="header">
      <NavLink to="/catalog" className="header-brand">
        LiveAuctions
      </NavLink>

      <nav className="header-nav">
        <NavLink to="/catalog">Catalog</NavLink>

        {user ? (
          <>
            <NavLink to="/finances">Finances</NavLink>
            <NavLink to="/create-auction">Create auction</NavLink>
            <button className="nav-logout" onClick={handleLogout}>
              Log out
            </button>
          </>
        ) : (
          <>
            <NavLink to="/login">Log in</NavLink>
            <NavLink to="/register">Register</NavLink>
          </>
        )}
      </nav>
    </header>
  );
}
