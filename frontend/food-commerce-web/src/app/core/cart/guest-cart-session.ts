export const GUEST_CART_SESSION_KEY = 'jp_guest_cart_session';

export const GUEST_CART_HEADER = 'X-Jp-Guest-Cart';

export function readGuestCartSession(storage: Storage): string | null {
  const value = storage.getItem(GUEST_CART_SESSION_KEY);
  return value && /^[0-9a-f-]{36}$/i.test(value) ? value : null;
}

export function writeGuestCartSession(storage: Storage, guestSessionId: string | null | undefined): void {
  if (guestSessionId && /^[0-9a-f-]{36}$/i.test(guestSessionId)) {
    storage.setItem(GUEST_CART_SESSION_KEY, guestSessionId);
  }
}