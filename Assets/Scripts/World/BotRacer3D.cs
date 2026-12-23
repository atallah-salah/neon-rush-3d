using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    public class RivalCarState
    {
        public string name;
        public int slotIndex;
        public bool isRemoteHuman;
        public int remoteActorNr;
        public BotDifficulty difficulty;
        public DeLoreanCar3D visual;
        public float z;
        public float u;
        public float targetU;
        public float speed;
        public float yaw;
        public int lives = 3;
        public bool finished;
        public bool eliminated;
        public float finishTime;
        public float weavePhase;
        public float respawnTimer;
    }

    /// Manages 3D synthwave AI rival cars (for Race 4P, Levels BeatBot, and Online Bot Backfill / Remote Humans).
    public class BotRacer3D : MonoBehaviour
    {
        private static readonly string[] BotNames = { "VOLT", "NOVA", "BLAZE", "ECHO", "RAZOR" };
        private static readonly int[] BotSkinIndices = { 1, 5, 2, 4, 3 };

        private RoadTrack3D _road;
        private readonly List<RivalCarState> _rivals = new List<RivalCarState>();

        public IReadOnlyList<RivalCarState> Rivals => _rivals;

        public void Initialize(RoadTrack3D road)
        {
            _road = road;
        }

        public void ClearRivals()
        {
            foreach (var r in _rivals)
                if (r.visual != null) Destroy(r.visual.gameObject);
            _rivals.Clear();
        }

        public void SpawnBotRivals(int count, BotDifficulty difficulty, float startSpeed)
        {
            ClearRivals();
            float[] startLanes = { -0.52f, 0.52f, -0.18f };
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("RivalCar_" + i);
                go.transform.SetParent(transform, false);
                var car = go.AddComponent<DeLoreanCar3D>();
                car.Initialize();
                car.ApplySkin(BotSkinIndices[i % BotSkinIndices.Length]);

                var r = new RivalCarState
                {
                    name = BotNames[i % BotNames.Length],
                    slotIndex = i + 1,
                    isRemoteHuman = false,
                    difficulty = difficulty,
                    visual = car,
                    z = 3.5f + i * 2.2f,
                    u = startLanes[i % startLanes.Length],
                    targetU = startLanes[i % startLanes.Length],
                    speed = startSpeed * (0.94f + i * 0.03f),
                    lives = 3,
                    weavePhase = i * 2.1f + 0.7f
                };
                PositionVisual(r);
                _rivals.Add(r);
            }
        }

        public void SpawnOnlineRivals(List<OnlineSlot> slots, int localActorNr, float startSpeed)
        {
            ClearRivals();
            float[] startLanes = { -0.55f, 0.55f, 0.18f };
            int idx = 0;
            foreach (var s in slots)
            {
                if (!s.occupied) continue;
                if (!s.isBot && s.actorNr == localActorNr) continue;

                var go = new GameObject("OnlineRival_" + idx);
                go.transform.SetParent(transform, false);
                var car = go.AddComponent<DeLoreanCar3D>();
                car.Initialize();
                car.ApplySkin(s.skinIndex > 0 ? s.skinIndex : BotSkinIndices[idx % BotSkinIndices.Length]);

                var r = new RivalCarState
                {
                    name = s.name,
                    slotIndex = idx + 1,
                    isRemoteHuman = !s.isBot,
                    remoteActorNr = s.actorNr,
                    difficulty = s.botDiff,
                    visual = car,
                    z = 2.5f + idx * 1.8f,
                    u = startLanes[idx % startLanes.Length],
                    targetU = startLanes[idx % startLanes.Length],
                    speed = startSpeed,
                    lives = 3,
                    weavePhase = idx * 1.9f
                };
                PositionVisual(r);
                _rivals.Add(r);
                idx++;
            }
        }

        public void ApplyRemoteState(int actorNr, float z, float u, float yaw, int lives, bool finished)
        {
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (!r.isRemoteHuman || r.remoteActorNr != actorNr) continue;
                r.z = Mathf.Lerp(r.z, z, 0.55f);
                r.u = Mathf.Lerp(r.u, u, 0.55f);
                r.yaw = yaw;
                r.lives = lives;
                r.finished = finished;
                r.eliminated = lives <= 0;
                PositionVisual(r);
                return;
            }
        }

        public void UpdateRivals(float dt, float playerZ, float playerU, float baseSpeed, float maxSpeed, float raceDistance, float elapsed)
        {
            for (int i = 0; i < _rivals.Count; i++)
            {
                var r = _rivals[i];
                if (r.eliminated)
                {
                    r.visual.SetVisible(false);
                    continue;
                }
                if (r.isRemoteHuman)
                {
                    PositionVisual(r);
                    continue;
                }
                if (r.finished)
                {
                    r.z += r.speed * 0.45f * dt;
                    PositionVisual(r);
                    continue;
                }

                if (r.respawnTimer > 0f)
                {
                    r.respawnTimer -= dt;
                    r.visual.SetVisible(Mathf.Sin(Time.time * 28f) > 0f);
                }
                else
                {
                    r.visual.SetVisible(true);
                }

                // Difficulty tuning + rubber-banding so races stay thrilling & fair
                float diffMul = r.difficulty == BotDifficulty.Easy ? 0.90f : (r.difficulty == BotDifficulty.Hard ? 1.04f : 0.97f);
                float distDelta = playerZ - r.z; // positive = player ahead
                float rubber = Mathf.Clamp(distDelta * 0.08f, -6f, 8f);
                float prog = Mathf.Clamp01(r.z / Mathf.Max(200f, raceDistance));
                float targetSpd = Mathf.Lerp(baseSpeed, maxSpeed, prog) * diffMul + rubber;
                r.speed = Mathf.Lerp(r.speed, Mathf.Clamp(targetSpd, 34f, maxSpeed * 1.06f), 1f - Mathf.Exp(-3f * dt));
                r.z += r.speed * dt;

                // AI lane weaving + polite overtaking around player
                r.weavePhase += dt * (0.75f + i * 0.18f);
                r.targetU = Mathf.Sin(r.weavePhase) * 0.54f;
                if (Mathf.Abs(r.z - playerZ) < 12f && Mathf.Abs(r.targetU - playerU) < 0.34f)
                    r.targetU = playerU > 0f ? -0.58f : 0.58f;

                float prevU = r.u;
                r.u = Mathf.Lerp(r.u, r.targetU, 1f - Mathf.Exp(-4.2f * dt));
                float steerVel = (r.u - prevU) / Mathf.Max(0.001f, dt);
                float roadYaw = Mathf.Atan(_road.GetSlopeX(r.z)) * Mathf.Rad2Deg;
                r.yaw = roadYaw * 0.55f + Mathf.Clamp(steerVel * 14f, -18f, 18f);

                if (raceDistance > 0f && r.z >= raceDistance)
                {
                    r.finished = true;
                    r.finishTime = elapsed;
                }

                PositionVisual(r);
            }
        }

        /// Returns 1-based player rank (1 = 1st place).
        public int GetPlayerRank(float playerZ)
        {
            int rank = 1;
            foreach (var r in _rivals)
                if (!r.eliminated && r.z > playerZ) rank++;
            return rank;
        }

        private void PositionVisual(RivalCarState r)
        {
            if (r.visual == null) return;
            float cx = _road.GetCenterX(r.z);
            float hw = _road.GetHalfWidth(r.z);
            r.visual.transform.position = new Vector3(cx + r.u * hw, 0f, r.z);
            r.visual.SetTilt(r.yaw, 0f, 0f);
        }
    }
}
