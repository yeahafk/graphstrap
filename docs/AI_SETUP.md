# Setting up shared AI for public Graphstrap builds

Never put a live API key directly inside a public GitHub repository or inside a `.exe` (even encrypted). Anyone can decompile a `.exe` with ILSpy or dnSpy and extract the key, or GitHub/Google will revoke it.

To let everyone who downloads `Graphstrap.exe` use AI safely with one shared key:

1. Deploy `cloudflare-worker/worker.js` to Cloudflare Workers (free plan includes 100,000 requests/day):
   ```powershell
   npm install -g wrangler
   wrangler login
   wrangler deploy cloudflare-worker/worker.js --name graphstrap-ai
   wrangler secret put GEMINI_API_KEY
   ```
   Paste your Gemini API key when `wrangler secret put` asks for it. The key stays only on Cloudflare's servers.

2. Add your Worker URL (`https://graphstrap-ai.<your-subdomain>.workers.dev`) as a GitHub Repository Secret named `GRAPHSTRAP_AI_PROXY` (or pass `-p:AiProxyUrl=https://...` when running `dotnet publish`).

3. Users can also paste their own Gemini key or proxy URL inside the **AI Assistant -> AI Connection Settings** panel, which saves it encrypted locally on their PC.
