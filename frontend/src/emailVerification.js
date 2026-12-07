// Demo only. No email is sent; this is not an authentication/security mechanism.
export const DEMO_CODE = '123456';
const challenges = new Map();
const TTL = 10 * 60 * 1000;
const COOLDOWN = 60 * 1000;
function publicChallenge(id, item) {
  return {verificationRequired:true, challengeId:id, email:item.email,
    expiresAt:new Date(item.expiresAt).toISOString(), resendAt:new Date(item.resendAt).toISOString()};
}
export function startDemoVerification(fields, now=Date.now()) {
  const id = globalThis.crypto?.randomUUID?.() || `${now}-${Math.random().toString(36).slice(2)}`;
  // Discard old challenges for this address and expired ones.
  const email=fields.email.trim().toLowerCase();
  for (const [key,item] of challenges) if(item.email===email || now-item.expiresAt>TTL) challenges.delete(key);
  const item={email,name:fields.name?.trim() || email.split('@')[0],expiresAt:now+TTL,resendAt:now+COOLDOWN,attempts:0};
  challenges.set(id,item);
  return publicChallenge(id,item);
}
export function resendDemoVerification(id, now=Date.now()) {
  const item=challenges.get(id);
  if(!item) throw new Error('Запит більше не дійсний. Почніть реєстрацію знову.');
  if(now<item.resendAt) throw new Error('Зачекайте перед повторним надсиланням.');
  item.expiresAt=now+TTL; item.resendAt=now+COOLDOWN; item.attempts=0;
  return publicChallenge(id,item);
}
export function confirmDemoVerification(id,code,now=Date.now()) {
  const item=challenges.get(id);
  if(!item || now>=item.expiresAt) throw new Error('Термін дії коду закінчився. Запросіть новий код.');
  if(item.attempts>=5) throw new Error('Забагато спроб. Запросіть новий код.');
  item.attempts++;
  if(code!==DEMO_CODE) throw new Error('Неправильний код підтвердження.');
  challenges.delete(id);
  return {user:{id:item.email,email:item.email,name:item.name},token:null};
}
export function normalizeChallenge(data) {
  if(data?.verificationRequired!==true || typeof data.challengeId!=='string' || !data.challengeId || typeof data.email!=='string' || !data.email || !Number.isFinite(Date.parse(data.expiresAt)) || !Number.isFinite(Date.parse(data.resendAt))) {
    throw new Error('Сервер не повернув дані підтвердження пошти. Перевірте контракт API.');
  }
  return {verificationRequired:true,challengeId:data.challengeId,email:data.email,expiresAt:data.expiresAt,resendAt:data.resendAt};
}
export function validateSession(data, demo=false) {
  if(!data?.user?.id || !data.user.email || (!demo && (typeof data.token!=='string' || !data.token))) throw new Error('Сервер не повернув дійсну сесію.');
  return data;
}
