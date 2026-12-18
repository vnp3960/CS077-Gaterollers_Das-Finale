const REVIEWS_KEY = "pilot_cat_reviews";
const MAX_REVIEWS = 50;

function setCorsHeaders(res) {
  res.setHeader("Access-Control-Allow-Origin", "*");
  res.setHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
  res.setHeader("Access-Control-Allow-Headers", "Content-Type");
}

function getRedisConfig() {
  const url =
    process.env.KV_REST_API_URL || process.env.UPSTASH_REDIS_REST_URL;
  const token =
    process.env.KV_REST_API_TOKEN || process.env.UPSTASH_REDIS_REST_TOKEN;
  if (!url || !token) return null;
  return { url: url.replace(/\/+$/, ""), token };
}

function getSupabaseConfig() {
  const url = process.env.SUPABASE_URL;
  const key =
    process.env.SUPABASE_SERVICE_ROLE_KEY || process.env.SUPABASE_ANON_KEY;
  if (!url || !key) return null;
  return { url: url.replace(/\/+$/, ""), key };
}

async function redisCommand(cfg, command) {
  const resp = await fetch(cfg.url, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${cfg.token}`,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(command)
  });
  if (!resp.ok) {
    const details = await resp.text();
    throw new Error(`Redis request failed (${resp.status}): ${details}`);
  }
  const data = await resp.json();
  if (data && data.error) {
    throw new Error(`Redis error: ${data.error}`);
  }
  return data;
}

async function redisPipeline(cfg, commands) {
  const resp = await fetch(`${cfg.url}/pipeline`, {
    method: "POST",
    headers: {
      Authorization: `Bearer ${cfg.token}`,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(commands)
  });
  if (!resp.ok) {
    const details = await resp.text();
    throw new Error(`Redis pipeline failed (${resp.status}): ${details}`);
  }
  const results = await resp.json();
  if (Array.isArray(results)) {
    const firstErr = results.find((r) => r && r.error);
    if (firstErr) throw new Error(`Redis error: ${firstErr.error}`);
  }
  return results;
}

async function readRequestBody(req) {
  if (req.body !== undefined && req.body !== null) return req.body;
  const chunks = [];
  for await (const chunk of req) {
    chunks.push(typeof chunk === "string" ? Buffer.from(chunk) : chunk);
  }
  return Buffer.concat(chunks).toString("utf8");
}

function sanitizeReviewInput(rawBody) {
  let body = rawBody;
  if (typeof rawBody === "string") {
    try {
      body = JSON.parse(rawBody || "{}");
    } catch {
      return { error: "Invalid JSON payload" };
    }
  }
  if (!body || typeof body !== "object") {
    return { error: "Request body must be a JSON object" };
  }

  const name = typeof body.name === "string" ? body.name.trim().slice(0, 32) : "";
  const comment =
    typeof body.comment === "string" ? body.comment.trim().slice(0, 280) : "";
  const rawRating = Number(body.rating);
  const rating = Number.isFinite(rawRating)
    ? Math.min(5, Math.max(1, Math.round(rawRating)))
    : 5;

  if (!name) return { error: "Pilot name is required" };
  if (!comment) return { error: "Review text is required" };

  return {
    review: {
      id: `${Date.now().toString(36)}-${Math.random().toString(36).slice(2, 8)}`,
      name,
      rating,
      comment,
      createdAt: new Date().toISOString()
    }
  };
}

function normalizeStoredReview(raw) {
  const item = typeof raw === "string" ? JSON.parse(raw) : raw;
  return {
    id: String(item.id || ""),
    name: typeof item.name === "string" ? item.name.slice(0, 32) : "Pilot",
    rating: Number.isFinite(Number(item.rating))
      ? Math.min(5, Math.max(1, Math.round(Number(item.rating))))
      : 5,
    comment: typeof item.comment === "string" ? item.comment.slice(0, 280) : "",
    createdAt: item.createdAt || item.created_at || ""
  };
}

export default async function handler(req, res) {
  setCorsHeaders(res);

  if (req.method === "OPTIONS") {
    return res.status(204).end();
  }

  if (req.method !== "GET" && req.method !== "POST") {
    return res.status(405).json({ error: "Method not allowed" });
  }

  const redis = getRedisConfig();
  const supabase = redis ? null : getSupabaseConfig();

  if (!redis && !supabase) {
    return res.status(503).json({
      error:
        "Universal reviews database not connected yet. Add Upstash Redis in Vercel Storage (or Supabase env vars)."
    });
  }

  try {
    if (req.method === "GET") {
      let reviews = [];
      if (redis) {
        const payload = await redisCommand(redis, [
          "LRANGE",
          REVIEWS_KEY,
          0,
          MAX_REVIEWS - 1
        ]);
        const list = Array.isArray(payload.result) ? payload.result : [];
        reviews = list
          .map((raw) => {
            try {
              return normalizeStoredReview(raw);
            } catch {
              return null;
            }
          })
          .filter(Boolean);
      } else {
        const resp = await fetch(
          `${supabase.url}/rest/v1/reviews?select=id,name,rating,comment,created_at&order=created_at.desc&limit=${MAX_REVIEWS}`,
          {
            headers: {
              apikey: supabase.key,
              Authorization: `Bearer ${supabase.key}`
            }
          }
        );
        if (!resp.ok) {
          throw new Error(`Supabase GET failed (${resp.status}): ${await resp.text()}`);
        }
        const rows = await resp.json();
        reviews = Array.isArray(rows) ? rows.map(normalizeStoredReview) : [];
      }

      res.setHeader("Cache-Control", "no-store");
      return res.status(200).json({ reviews });
    }

    // POST new review
    const rawBody = await readRequestBody(req);
    const parsed = sanitizeReviewInput(rawBody);
    if (parsed.error) {
      return res.status(400).json({ error: parsed.error });
    }

    if (redis) {
      await redisPipeline(redis, [
        ["LPUSH", REVIEWS_KEY, JSON.stringify(parsed.review)],
        ["LTRIM", REVIEWS_KEY, 0, MAX_REVIEWS - 1]
      ]);
    } else {
      const resp = await fetch(`${supabase.url}/rest/v1/reviews`, {
        method: "POST",
        headers: {
          apikey: supabase.key,
          Authorization: `Bearer ${supabase.key}`,
          "Content-Type": "application/json",
          Prefer: "return=representation"
        },
        body: JSON.stringify({
          name: parsed.review.name,
          rating: parsed.review.rating,
          comment: parsed.review.comment
        })
      });
      if (!resp.ok) {
        throw new Error(`Supabase POST failed (${resp.status}): ${await resp.text()}`);
      }
    }

    return res.status(201).json({ review: parsed.review });
  } catch (err) {
    console.error("Reviews API error:", err);
    return res
      .status(502)
      .json({ error: err.message || "Unexpected error handling reviews" });
  }
}
