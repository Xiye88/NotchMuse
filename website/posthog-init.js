(function () {
  if (typeof window === "undefined" || window.__notchmusePostHogLoaded) return;
  window.__notchmusePostHogLoaded = true;

  var s = document.createElement("script");
  s.async = true;
  s.src = "/t/static/array.js";
  s.onload = function () {
    if (!window.posthog || typeof window.posthog.init !== "function") return;
    window.posthog.init("phc_BrVaMmLTntrPQqULx5tdJqpxDCRH75Kq2PQbB56kw25u", {
      api_host: "https://notchmuse.com/t",
      ui_host: "https://us.posthog.com",
      person_profiles: "identified_only",
      capture_pageview: true,
      capture_pageleave: true,
      autocapture: true,
      disable_session_recording: false,
      session_recording: {
        maskAllInputs: true
      }
    });
  };
  document.head.appendChild(s);
})();
