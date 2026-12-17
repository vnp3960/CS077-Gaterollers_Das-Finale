function parseOneBasedRank(rawRank, index) {
  if (rawRank === null || rawRank === undefined || rawRank === "") {
    return index + 1;
  }
  const numeric = Number(rawRank);
  // Unity Leaderboards REST API returns 0-based ranks (0 = #1)
  return Number.isFinite(numeric) && numeric >= 0 ? numeric + 1 : index + 1;
}

function formatPlayerName(rawName, playerId) {
  const baseName = typeof rawName === "string" ? rawName.split("#")[0].trim() : "";
  return baseName || playerId || "Pilot";
}

// scoped to Development
export default async function handler(req, res) {
  res.setHeader("Access-Control-Allow-Origin", "*");
  res.setHeader("Access-Control-Allow-Methods", "GET, OPTIONS");

  if (req.method === "OPTIONS") {
    return res.status(204).end();
  }

  if (req.method !== "GET") {
    return res.status(405).json({ error: "Method not allowed" });
  }

  const projectId = process.env.UNITY_PROJECT_ID;
  const keyId = process.env.UNITY_KEY_ID;
  const keySecret = process.env.UNITY_KEY_SECRET;
  const environmentId =
    process.env.UNITY_ENVIRONMENT_ID || "674a7593-d9c5-47e8-a361-d5e37478e5f5";
  const environmentName = process.env.UNITY_ENVIRONMENT || "Development";

  if (!projectId || !keyId || !keySecret) {
    return res
      .status(500)
      .json({ error: "Missing Unity environment variables on Vercel" });
  }

  try {
    const basicAuth = Buffer.from(`${keyId}:${keySecret}`).toString("base64");
    const tokenUrl =
      `https://services.api.unity.com/auth/v1/token-exchange?projectId=${encodeURIComponent(projectId)}` +
      `&environmentId=${encodeURIComponent(environmentId)}`;

    const tokenRes = await fetch(tokenUrl, {
      method: "POST",
      headers: {
        Authorization: `Basic ${basicAuth}`,
        "Content-Type": "application/json"
      },
      body: JSON.stringify({ scopes: [] })
    });

    if (!tokenRes.ok) {
      const details = await tokenRes.text();
      console.error("Unity token exchange failed:", tokenRes.status, details);
      return res
        .status(502)
        .json({ error: `Unity token exchange failed (${tokenRes.status})`, details });
    }

    const { accessToken } = await tokenRes.json();
    if (!accessToken) {
      return res
        .status(502)
        .json({ error: "Unity token response missing accessToken" });
    }

    const scoresUrl =
      `https://leaderboards.services.api.unity.com/v1/projects/${encodeURIComponent(projectId)}` +
      `/leaderboards/pilot_cat_high_scores/scores?offset=0&limit=10&includeMetadata=false`;

    const scoresRes = await fetch(scoresUrl, {
      headers: {
        Authorization: `Bearer ${accessToken}`,
        UnityEnvironment: environmentName
      }
    });

    if (!scoresRes.ok) {
      const details = await scoresRes.text();
      console.error("Unity scores request failed:", scoresRes.status, details);
      return res
        .status(502)
        .json({ error: `Unity scores request failed (${scoresRes.status})`, details });
    }

    const data = await scoresRes.json();
    const results = (data.results || []).map((entry, index) => ({
      rank: parseOneBasedRank(entry.rank, index),
      playerName: formatPlayerName(entry.playerName, entry.playerId),
      score: Number.isFinite(Number(entry.score)) ? Math.round(Number(entry.score)) : 0
    }));

    res.setHeader("Cache-Control", "s-maxage=30, stale-while-revalidate");
    return res.status(200).json({ results });
  } catch (err) {
    console.error("Unexpected leaderboard error:", err);
    return res
      .status(502)
      .json({ error: err.message || "Unexpected error fetching leaderboard" });
  }
}