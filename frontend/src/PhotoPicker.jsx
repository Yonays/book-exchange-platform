import React, {useEffect, useRef, useState} from 'react';
import {validatePhoto} from './photos.js';

export function PhotoPicker({photo, onChange, busy}) {
  const input = useRef(null);
  const [preview, setPreview] = useState('');
  const [error, setError] = useState('');
  useEffect(() => {
    if (!photo) { setPreview(''); return; }
    const url = URL.createObjectURL(photo);
    setPreview(url);
    return () => URL.revokeObjectURL(url);
  }, [photo]);
  function select(event) {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (!file) return;
    const problem = validatePhoto(file);
    if (problem) { setError(problem); return; }
    setError('');
    onChange(file);
  }
  function remove() { onChange(null); setError(''); }
  return <fieldset className="photo-picker" disabled={busy}>
    <legend>Фотографія книги (необов’язково)</legend>
    <input ref={input} type="file" accept="image/jpeg,image/png,image/webp" onChange={select} hidden aria-label="Вибрати фотографію книги"/>
    {!photo ? <button type="button" className="photo-drop" onClick={()=>input.current.click()}>
      <svg width="30" height="30" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.6" aria-hidden="true"><rect x="3" y="4" width="18" height="16" rx="2"/><circle cx="8" cy="9" r="1.5"/><path d="m3 17 5-5 4 4 4-5 5 6"/></svg>
      <strong>Вибрати фотографію</strong><span>JPG, PNG, WEBP · до 5 МБ</span>
    </button> : <div className="photo-preview">
      {preview && <img src={preview} alt="Попередній перегляд фотографії книги" onError={()=>{onChange(null);setError('Не вдалося відкрити зображення. Виберіть інший файл.')}}/>}
      <div className="photo-meta"><strong>{photo.name}</strong><span>{(photo.size/1024).toFixed(0)} КБ</span><div className="photo-actions"><button type="button" className="secondary" onClick={()=>input.current.click()}>Замінити</button><button type="button" className="delete" onClick={remove}>Видалити</button></div></div>
    </div>}
    {error && <p className="error" role="alert">{error}</p>}
    <p className="photo-hint">Додайте фото саме вашого примірника. Публікація з фото на сервері потребує підтримки API завантаження.</p>
  </fieldset>;
}
