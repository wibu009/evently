// Applies the saved theme before first paint (no light/dark flash). External on purpose: the apps' Content-Security-Policy
// allows scripts from this origin only, with no inline scripts.
try {
  var t = localStorage.getItem("evently-theme") || "dark"
  var dark = t === "dark" || (t === "system" && matchMedia("(prefers-color-scheme: dark)").matches)
  document.documentElement.classList.toggle("dark", dark)
  document.documentElement.style.colorScheme = dark ? "dark" : "light"
} catch (e) {
  // Storage can be unavailable (private mode): keep the default theme.
}
