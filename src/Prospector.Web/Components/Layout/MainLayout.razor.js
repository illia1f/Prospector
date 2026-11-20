// Remembers the colour mode in a cookie, the only store the server can read while it prerenders the page.
export function saveColorMode(cookieName, value) {
    document.cookie = `${cookieName}=${value}; path=/; max-age=31536000; samesite=lax`;
}
