(function () {
  if (typeof window === "undefined" || window.__notchmusePostHogLoaded) return;
  window.__notchmusePostHogLoaded = true;

  var s = document.createElement("script");
  s.async = true;
  s.src = "/t/static/array.js";
  s.onload = function () {
    if (!window.posthog || typeof window.posthog.init !== "function") return;
    var privateTool = document.body.hasAttribute("data-private-tool");
    window.posthog.init("phc_BrVaMmLTntrPQqULx5tdJqpxDCRH75Kq2PQbB56kw25u", {
      api_host: "https://notchmuse.com/t",
      ui_host: "https://us.posthog.com",
      person_profiles: "identified_only",
      capture_pageview: true,
      capture_pageleave: true,
      autocapture: !privateTool,
      disable_session_recording: privateTool,
      capture_performance: privateTool ? false : undefined,
      session_recording: {
        maskAllInputs: true
      }
    });
    window.dispatchEvent(new Event("notchmuse:posthog-ready"));
  };
  document.head.appendChild(s);
})();
