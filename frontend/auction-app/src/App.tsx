import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from './context/AuthContext';
import Header from './components/Header';
import CatalogPage from './pages/CatalogPage';
import CatalogItemPage from './pages/CatalogItemPage';
import LiveAuctionPage from './pages/LiveAuctionPage';
import FinancesPage from './pages/FinancesPage';
import LoginPage from './pages/LoginPage';
import RegisterPage from './pages/RegisterPage';
import CreateAuctionPage from './pages/CreateAuctionPage';

export default function App() {
  return (
    <AuthProvider>
      <BrowserRouter>
        <Header />
        <main className="main-content">
          <Routes>
            <Route path="/" element={<Navigate to="/catalog" replace />} />
            <Route path="/catalog" element={<CatalogPage />} />
            <Route path="/catalog/:itemId" element={<CatalogItemPage />} />
            <Route path="/live-auction/:bidId" element={<LiveAuctionPage />} />
            <Route path="/finances" element={<FinancesPage />} />
            <Route path="/login" element={<LoginPage />} />
            <Route path="/register" element={<RegisterPage />} />
            <Route path="/create-auction" element={<CreateAuctionPage />} />
          </Routes>
        </main>
      </BrowserRouter>
    </AuthProvider>
  );
}
