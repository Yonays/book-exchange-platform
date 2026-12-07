import React,{useEffect,useState} from 'react';
import {DEMO_CODE} from './emailVerification.js';

export function EmailVerification({challenge,demo,busy,onConfirm,onResend,onBack}) {
  const [code,setCode]=useState('');
  const [now,setNow]=useState(Date.now());
  useEffect(()=>{const timer=setInterval(()=>setNow(Date.now()),1000);return()=>clearInterval(timer)},[]);
  useEffect(()=>{setCode('');setNow(Date.now())},[challenge.challengeId,challenge.expiresAt]);
  const remaining=Math.max(0,Math.ceil((Date.parse(challenge.resendAt)-now)/1000));
  const expires=Math.max(0,Math.ceil((Date.parse(challenge.expiresAt)-now)/1000));
  return <form className="form verification-form" onSubmit={e=>{e.preventDefault();onConfirm(code)}}>
    <div className="verification-intro">
      <span className="verification-icon" aria-hidden="true">✉</span>
      <p>{demo?'Тестове підтвердження для':'Введіть код підтвердження для'} <strong>{challenge.email}</strong></p>
      {demo&&<p className="notice">Демонстрація: лист не надсилається. Тестовий код: <strong>{DEMO_CODE}</strong>.</p>}
    </div>
    <label htmlFor="email-code">Код підтвердження (6 цифр)
      <input id="email-code" className="verification-code" type="text" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} placeholder="000000" required value={code} onChange={e=>setCode(e.target.value.replace(/[^0-9]/g,'').slice(0,6))} disabled={busy}/>
    </label>
    <p className="muted">{expires>0?`Код дійсний ще ${Math.floor(expires/60)}:${String(expires%60).padStart(2,'0')}`:'Термін дії коду закінчився. Запросіть новий.'}</p>
    <button className="primary" disabled={busy||code.length!==6||expires===0}>{busy?'Зачекайте…':'Підтвердити пошту'}</button>
    <button type="button" className="secondary" disabled={busy||remaining>0} onClick={onResend}>{remaining>0?`Надіслати повторно через ${remaining} с`:'Надіслати код повторно'}</button>
    <button type="button" className="text-button" disabled={busy} onClick={onBack}>Назад до входу / реєстрації</button>
  </form>;
}
