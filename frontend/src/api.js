// API contract matches BookExchange.Api controllers in the supplied project.
import { demoBooks } from './data.js';
const base = (import.meta.env.VITE_API_URL || 'http://localhost:8080/api').replace(/\/$/, '');
export const demoMode = import.meta.env.VITE_DEMO_MODE === 'true';
export function read(key, fallback) { try { return JSON.parse(localStorage.getItem('bookex:'+key)) ?? fallback; } catch { return fallback; } }
export function write(key, value) { localStorage.setItem('bookex:'+key, JSON.stringify(value)); }
async function request(path, {method='GET', body, token}={}) {
  let response;
  try { response = await fetch(base + path, {method, headers:{...(body ? {'Content-Type':'application/json'} : {}), ...(token ? {Authorization:`Bearer ${token}`} : {})}, ...(body ? {body:JSON.stringify(body)} : {})}); } catch { throw new Error('Не вдалося підключитися до сервера. Перевірте, чи запущено backend (dotnet run) і чи правильний VITE_API_URL.'); }
  const data = response.status === 204 ? null : await response.json().catch(()=>null);
  if (!response.ok) {
    const validation = Object.values(data?.errors || {}).flat().join(' ');
    throw new Error(data?.message || validation || (response.status === 401 ? 'Сесія недійсна. Увійдіть повторно.' : `Помилка сервера (${response.status})`));
  }
  return data;
}
const uid = () => globalThis.crypto?.randomUUID?.() || `${Date.now()}-${Math.random().toString(36).slice(2)}`;
export const api = {
  async books() { return demoMode ? read('books',demoBooks) : request('/books'); },
  async addBook(book, session) {
    if (!demoMode) return request('/books',{method:'POST',body:book,token:session.token});
    const item = {...book,id:uid(),owner:session.user.name,ownerId:session.user.id,cover:Date.now()%6};
    write('books',[item,...read('books',demoBooks)]); return item;
  },
  async removeBook(id, session) {
    if (!demoMode) return request('/books/'+encodeURIComponent(id),{method:'DELETE',token:session.token});
    const books = read('books',demoBooks); if (!books.some(b=>b.id===id && b.ownerId===session.user.id)) throw new Error('Це не ваше оголошення');
    write('books',books.filter(b=>b.id!==id));
  },
  async signIn(fields, register) {
    if (!demoMode) return request(register?'/auth/register':'/auth/login',{method:'POST',body:fields});
    // Demo only: no passwords are stored and no identity is verified.
    return {user:{id:fields.email.toLowerCase(),name:fields.name?.trim() || fields.email.split('@')[0],email:fields.email.toLowerCase()},token:null};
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
