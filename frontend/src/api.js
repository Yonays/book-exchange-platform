// API contract matches BookExchange.Api controllers in the supplied project.
import { demoBooks } from './data.js';
import {validatePhoto, demoPhotoUrl} from './photos.js';
import {startDemoVerification, resendDemoVerification, confirmDemoVerification, normalizeChallenge, validateSession} from './emailVerification.js';
const base = (import.meta.env.VITE_API_URL || 'http://localhost:8080/api').replace(/\/$/, '');
export const demoMode = import.meta.env.VITE_DEMO_MODE === 'true';
export const emailVerificationEnabled = demoMode || import.meta.env.VITE_EMAIL_VERIFICATION === 'true';
export function resolveImageUrl(value) {
  if (typeof value !== 'string' || !value) return '';
  if (demoMode && /^data:image\/(jpeg|png|webp);base64,/i.test(value)) return value;
  try {
    const origin = new URL(base, window.location.origin).origin;
    const url = new URL(value, origin + '/');
    return ['http:', 'https:'].includes(url.protocol) ? url.href : '';
  } catch { return ''; }
}
export function read(key, fallback) { try { return JSON.parse(localStorage.getItem('bookex:'+key)) ?? fallback; } catch { return fallback; } }
export function write(key, value) { localStorage.setItem('bookex:'+key, JSON.stringify(value)); }
async function request(path, {method='GET', body, token}={}) {
  const multipart = body instanceof FormData;
  let response;
  try { response = await fetch(base + path, {method, headers:{...(body && !multipart ? {'Content-Type':'application/json'} : {}), ...(token ? {Authorization:`Bearer ${token}`} : {})}, ...(body ? {body:multipart ? body : JSON.stringify(body)} : {})}); } catch { throw new Error('Не вдалося підключитися до сервера. Перевірте, чи запущено backend (dotnet run) і чи правильний VITE_API_URL.'); }
  const data = response.status === 204 ? null : await response.json().catch(()=>null);
  if (!response.ok) {
    if (emailVerificationEnabled && path === '/auth/login' && response.status === 403 && data?.verificationRequired === true) return normalizeChallenge(data);
    if (['/auth/register-with-verification','/auth/verify-email','/auth/resend-code'].includes(path) && [404,405,501].includes(response.status)) throw new Error('Бекенд ще не підтримує підтвердження пошти. Зверніться до адміністратора.');
    if (path === '/books/with-image' && [404,405,415,501].includes(response.status)) throw new Error('Бекенд ще не підтримує завантаження фото. Видаліть фото, щоб опублікувати книгу без нього, або перевірте демо-режим.');
    const validation = Object.values(data?.errors || {}).flat().join(' ');
    throw new Error(data?.message || validation || (response.status === 401 ? 'Сесія недійсна. Увійдіть повторно.' : `Помилка сервера (${response.status})`));
  }
  return data;
}
const uid = () => globalThis.crypto?.randomUUID?.() || `${Date.now()}-${Math.random().toString(36).slice(2)}`;
export const api = {
  async books() { return demoMode ? read('books',demoBooks) : request('/books'); },
  async addBook(book, session, photo = null) {
    if (photo) { const error = validatePhoto(photo); if (error) throw new Error(error); }
    if (!demoMode) {
      if (!photo) return request('/books',{method:'POST',body:book,token:session.token});
      // Proposed contract: backend developer must implement this route.
      const body = new FormData();
      for (const [key,value] of Object.entries(book)) body.append(key,String(value));
      body.append('image',photo,photo.name);
      return request('/books/with-image',{method:'POST',body,token:session.token});
    }
    const imageUrl = photo ? await demoPhotoUrl(photo) : null;
    const item = {...book,id:uid(),owner:session.user.name,ownerId:session.user.id,cover:Date.now()%6,imageUrl};
    try { write('books',[item,...read('books',demoBooks)]); }
    catch { throw new Error('Не вдалося зберегти книгу. Можливо, сховище браузера переповнене. Видаліть непотрібні оголошення або виберіть менше фото.'); }
    return item;
  },
  async removeBook(id, session) {
    if (!demoMode) return request('/books/'+encodeURIComponent(id),{method:'DELETE',token:session.token});
    const books = read('books',demoBooks); if (!books.some(b=>b.id===id && b.ownerId===session.user.id)) throw new Error('Це не ваше оголошення');
    write('books',books.filter(b=>b.id!==id));
  },
  async signIn(fields, register) {
    if (register && emailVerificationEnabled) {
      if (demoMode) return startDemoVerification(fields);
      return normalizeChallenge(await request('/auth/register-with-verification',{method:'POST',body:fields}));
    }
    if (!demoMode) {
      const result=await request(register?'/auth/register':'/auth/login',{method:'POST',body:fields});
      return emailVerificationEnabled && result?.verificationRequired===true ? normalizeChallenge(result) : validateSession(result);
    }
    // Demo login is local only and does not verify identity.
    return {user:{id:fields.email.trim().toLowerCase(),name:fields.name?.trim() || fields.email.split('@')[0],email:fields.email.trim().toLowerCase()},token:null};
  },
  async verifyEmail(challengeId,code) {
    if (!/^[0-9]{6}$/.test(code)) throw new Error('Введіть шестизначний код.');
    if (demoMode) return confirmDemoVerification(challengeId,code);
    return validateSession(await request('/auth/verify-email',{method:'POST',body:{challengeId,code}}));
  },
  async resendEmail(challengeId) {
    if (demoMode) return resendDemoVerification(challengeId);
    return normalizeChallenge(await request('/auth/resend-code',{method:'POST',body:{challengeId}}));
  },
  async requests(session) { return demoMode ? read('requests',[]).filter(r=>r.senderId===session.user.id || r.ownerId===session.user.id) : request('/requests',{token:session.token}); },
  async sendRequest(book, fields, session) {
    if (!demoMode) return request('/requests',{method:'POST',body:{bookId:book.id,...fields},token:session.token});
    const r = {id:uid(),bookId:book.id,bookTitle:book.title,ownerId:book.ownerId,owner:book.owner,senderId:session.user.id,sender:session.user.name,...fields,status:'pending'};
    write('requests',[r,...read('requests',[])]); return r;
  },
  async updateRequest(id,status,session) {
    if (!demoMode) return request('/requests/'+encodeURIComponent(id),{method:'PATCH',body:{status},token:session.token});
    const items=read('requests',[]); if (!items.some(r=>r.id===id && r.ownerId===session.user.id && r.status==='pending')) throw new Error('Запит недоступний');
    write('requests',items.map(r=>r.id===id?{...r,status}:r));
  }
};
