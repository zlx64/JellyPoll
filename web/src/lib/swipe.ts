// Swipe-to-remove for list rows on touch screens. The row needs `touch-action: pan-y`,
// so the browser keeps vertical scrolling and only sideways movement arrives here.

export interface SwipeOptions {
  enabled: boolean;
  onSwipe: () => void;
}

const START_PX = 12;
const TRIGGER_FRACTION = 0.4; // of the row width, so a careless brush does nothing

export function swipeLeft(node: HTMLElement, options: SwipeOptions) {
  let current = options;
  let pointerId: number | null = null;
  let startX = 0;
  let startY = 0;
  let dx = 0;
  let swiping = false;
  let swallowClick = false;

  function reset() {
    pointerId = null;
    swiping = false;
    node.classList.remove('swiping', 'armed');
    // Not `transform`: reordering already uses that one.
    node.style.translate = '';
  }

  function onDown(event: PointerEvent) {
    swallowClick = false;
    if (!current.enabled || event.pointerType === 'mouse' || !event.isPrimary) return;
    pointerId = event.pointerId;
    startX = event.clientX;
    startY = event.clientY;
    dx = 0;
  }

  function onMove(event: PointerEvent) {
    if (event.pointerId !== pointerId) return;
    dx = event.clientX - startX;
    if (!swiping) {
      const dy = Math.abs(event.clientY - startY);
      if (Math.max(Math.abs(dx), dy) < START_PX) return;
      if (dx > 0 || dy > -dx) {
        pointerId = null; // a scroll or a swipe the other way
        return;
      }
      swiping = true;
      node.setPointerCapture(event.pointerId);
      node.classList.add('swiping');
    }
    node.style.translate = `${Math.min(0, dx)}px 0`;
    node.classList.toggle('armed', isFarEnough());
  }

  function isFarEnough(): boolean {
    return -dx >= node.offsetWidth * TRIGGER_FRACTION;
  }

  function onUp(event: PointerEvent) {
    if (event.pointerId !== pointerId) return;
    const remove = swiping && isFarEnough();
    swallowClick = swiping; // don't also press what the finger started on
    reset();
    if (remove) current.onSwipe();
  }

  function onCancel(event: PointerEvent) {
    if (event.pointerId === pointerId) reset();
  }

  function onClick(event: MouseEvent) {
    if (!swallowClick) return;
    swallowClick = false;
    event.preventDefault();
    event.stopPropagation();
  }

  node.addEventListener('pointerdown', onDown);
  node.addEventListener('pointermove', onMove);
  node.addEventListener('pointerup', onUp);
  node.addEventListener('pointercancel', onCancel);
  node.addEventListener('click', onClick, true);

  return {
    update(next: SwipeOptions) {
      current = next;
    },
    destroy() {
      node.removeEventListener('pointerdown', onDown);
      node.removeEventListener('pointermove', onMove);
      node.removeEventListener('pointerup', onUp);
      node.removeEventListener('pointercancel', onCancel);
      node.removeEventListener('click', onClick, true);
    }
  };
}
