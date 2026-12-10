// GET /api/token -> { token, region }
// Swaps the Azure Speech key (kept in the Static Web App's settings as SPEECH_KEY and SPEECH_REGION)
// for a token that only works for 10 minutes, so the key itself never reaches the browser.
module.exports = async function (context, req) {
  const key = process.env.SPEECH_KEY;
  const region = process.env.SPEECH_REGION;
  if (!key || !region) {
    context.res = { status: 500, body: "Speech isn't set up on the server (SPEECH_KEY / SPEECH_REGION)." };
    return;
  }
  try {
    const r = await fetch(`https://${region}.api.cognitive.microsoft.com/sts/v1.0/issueToken`, {
      method: "POST",
      headers: { "Ocp-Apim-Subscription-Key": key, "Content-Length": "0" }
    });
    if (!r.ok) {
      context.res = { status: 502, body: `Azure answered ${r.status}.` };
      return;
    }
    context.res = {
      headers: { "Content-Type": "application/json", "Cache-Control": "no-store" },
      body: { token: await r.text(), region }
    };
  } catch (e) {
    context.res = { status: 502, body: "Couldn't reach Azure Speech." };
  }
};
