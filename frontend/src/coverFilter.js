// The same URL is used by the book card and the catalog filter.
const knownCovers = {
  '1984|джордж орвелл': '9780451524935',
  'гобіт|дж. р. р. толкін': '9780547928227',
  'дюна|френк герберт': '9780441172719',
  'шерлок голмс|артур конан дойл': '9780553328257',
  'атомні звички|джеймс клір': '9780735211292',
  'маленький принц|антуан де сент-екзюпері': '9780156012195'
};

export function bookCoverUrl(book, resolveImageUrl) {
  const custom = resolveImageUrl(book.imageUrl);
  if (custom) return custom;
  const key = `${String(book.title ?? '').trim().toLowerCase()}|${String(book.author ?? '').trim().toLowerCase()}`;
  const isbn = knownCovers[key];
  return isbn ? `https://covers.openlibrary.org/b/isbn/${isbn}-M.jpg?default=false` : '';
}

// Do not count a broken URL (or a 1px placeholder) as a real cover.
export function probeCover(url, {timeout = 12000, signal} = {}) {
  if (!url || signal?.aborted) return Promise.resolve(false);
  return new Promise(resolve => {
    const image = new Image();
    let timer;
    function finish(available) {
      clearTimeout(timer);
      image.onload = image.onerror = null;
      signal?.removeEventListener('abort', abort);
      resolve(available);
    }
    function abort() { finish(false); }
    image.onload = () => finish(image.naturalWidth > 1 && image.naturalHeight > 1);
    image.onerror = () => finish(false);
    signal?.addEventListener('abort', abort, {once:true});
    timer = setTimeout(() => finish(false), timeout);
    image.src = url;
  });
}

export function matchesCoverFilter(url, filter, results) {
  if (filter === 'all') return true;
  const hasCover = !url ? false : results?.get(url);
  if (hasCover === undefined) return false;
  return filter === 'with' ? hasCover === true : hasCover === false;
}
