import axios from 'axios';

function getAntiForgeryToken(): string | null {
  const meta = document.querySelector<HTMLMetaElement>('meta[name="request-verification-token"]');
  return meta?.content ?? null;
}

export const httpClient = axios.create({
  baseURL: '/',
  headers: {
    'X-Requested-With': 'XMLHttpRequest',
    'Content-Type': 'application/json'
  }
});

httpClient.interceptors.request.use((config) => {
  const token = getAntiForgeryToken();
  if (token) {
    config.headers.set('RequestVerificationToken', token);
  }
  return config;
});
