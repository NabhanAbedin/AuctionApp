import type { LoginUserDto, RegisterUserDto, LoginResultDto } from '../DTOs/AuthDTOs';

const BASE_URL = import.meta.env.VITE_AUTH_URL;

export async function register(dto: RegisterUserDto): Promise<LoginResultDto> {
  const res = await fetch(`${BASE_URL}/register`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(dto),
  });
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || 'Registration failed');
  }
  return res.json();
}

export async function login(dto: LoginUserDto): Promise<LoginResultDto> {
  const res = await fetch(`${BASE_URL}/login`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(dto),
  });
  if (!res.ok) {
    const text = await res.text();
    throw new Error(text || 'Login failed');
  }
  return res.json();
}
