import { jwtDecode } from 'jwt-decode';

interface JwtPayload {
  userId: string;
  unique_name: string;
  exp: number;
}

export function decodeToken(token: string): { userId: string; username: string } | null {
  try {
    const payload = jwtDecode<JwtPayload>(token);
    return { userId: payload.userId, username: payload.unique_name };
  } catch {
    return null;
  }
}

export function isTokenExpired(token: string): boolean {
  try {
    const payload = jwtDecode<JwtPayload>(token);
    return payload.exp * 1000 < Date.now();
  } catch {
    return true;
  }
}

export function formatUtcToLocal(utcDateStr: string): string {
  const date = new Date(utcDateStr.endsWith('Z') ? utcDateStr : utcDateStr + 'Z');
  return date.toLocaleString(undefined, {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function formatTime(utcDateStr: string): string {
  const date = new Date(utcDateStr.endsWith('Z') ? utcDateStr : utcDateStr + 'Z');
  return date.toLocaleTimeString(undefined, { hour: '2-digit', minute: '2-digit' });
}

export function isAuctionActive(startTime: string, endTime: string): boolean {
  const now = Date.now();
  const start = new Date(startTime.endsWith('Z') ? startTime : startTime + 'Z').getTime();
  const end = new Date(endTime.endsWith('Z') ? endTime : endTime + 'Z').getTime();
  return now >= start && now <= end;
}

export function formatCategory(category: string): string {
  return category
    .split('_')
    .map((w) => w.charAt(0) + w.slice(1).toLowerCase())
    .join(' ');
}
