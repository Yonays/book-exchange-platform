export const MAX_PHOTO_SIZE = 5 * 1024 * 1024;
const TYPES = ['image/jpeg', 'image/png', 'image/webp'];
export function validatePhoto(file) {
  if (!file || !TYPES.includes(file.type)) return 'Оберіть файл JPG, PNG або WEBP.';
  if (file.size === 0) return 'Файл порожній.';
  if (file.size > MAX_PHOTO_SIZE) return 'Максимальний розмір фотографії — 5 МБ.';
  return '';
}
// Demo only: reduce photo size to fit browser localStorage more easily.
export async function demoPhotoUrl(file) {
  const url = URL.createObjectURL(file);
  try {
    const img = new Image();
    img.src = url;
    await img.decode();
    const factor = Math.min(1, 1000 / Math.max(img.naturalWidth,img.naturalHeight));
    const canvas = document.createElement('canvas');
    canvas.width = Math.max(1, Math.round(img.naturalWidth*factor));
    canvas.height = Math.max(1, Math.round(img.naturalHeight*factor));
    const ctx = canvas.getContext('2d');
    ctx.fillStyle = '#fff'; ctx.fillRect(0,0,canvas.width,canvas.height);
    ctx.drawImage(img,0,0,canvas.width,canvas.height);
    return canvas.toDataURL('image/jpeg',0.72);
  } catch { throw new Error('Не вдалося обробити фотографію. Спробуйте інший файл.'); }
  finally { URL.revokeObjectURL(url); }
}
