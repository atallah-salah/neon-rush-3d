using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace NeonRush3D
{
    public class OnlineSlot
    {
        public bool occupied;
        public bool isBot;
        public int actorNr;
        public string name;
        public bool ready;
        public int skinIndex;
        public BotDifficulty botDiff = BotDifficulty.Normal;
    }

    /// Photon Realtime JS online session with Quick Match, Room Code Create/Join, Bot Backfill,
    /// and 20Hz live 3D car sync. Gracefully falls back to local Bot-Fill Lobby when photon_appid is not configured.
    public class OnlineSession3D : MonoBehaviour
    {
        public const int MaxSlots = 4;
        public const int EvTick = 1;
        private const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static OnlineSession3D Instance { get; private set; }

        public bool LivePhotonConfigured { get; private set; }
        public bool ConnectedLive { get; private set; }
        public bool InRoom { get; private set; }
        public bool IsHost { get; private set; } = true;
        public string RoomCode { get; private set; } = "";
        public string StatusText { get; private set; } = "";
        public int MyActorNr { get; private set; } = 1;
        public readonly List<OnlineSlot> Slots = new List<OnlineSlot>(MaxSlots);

        public event Action OnLobbyChanged;
        public event Action OnRaceStartRequested;
        public event Action<int, float, float, float, int, bool> OnRemoteTick;

        private string _appId = "";
        private bool _connecting;
        private float _tickAccum;

        [Serializable] private class PollWrap { public double t; public NetEvt[] list; }
        [Serializable] private class NetEvt { public string e, s, name, msg, d; public int me, master, c, a; public NetActor[] actors; }
        [Serializable] private class NetActor { public int nr; public string n; public bool r; public int k; }

        public static OnlineSession3D Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("OnlineSession3D");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<OnlineSession3D>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            ResetSlots();

            var ta = Resources.Load<TextAsset>("photon_appid");
            _appId = ta != null ? ta.text.Trim() : "";
            LivePhotonConfigured = _appId.Length >= 8 && NetBridge3D.Supported;
            StatusText = LivePhotonConfigured
                ? "PHOTON REALTIME READY"
                : "BOT-FILL LOBBY READY (NO PHOTON APPID)";
        }

        private void ResetSlots()
        {
            Slots.Clear();
            for (int i = 0; i < MaxSlots; i++)
                Slots.Add(new OnlineSlot { occupied = false, name = "" });
        }

        public void QuickMatch()
        {
            string code = GenerateCode();
            if (LivePhotonConfigured)
            {
                EnsureConnected();
                NetBridge3D.Call("{\"op\":\"quick\",\"code\":\"" + code + "\",\"name\":\"" + SaveData.PlayerName + "\",\"k\":" + SaveData.SelectedSkin + "}");
                StatusText = "MATCHMAKING...";
            }
            else
            {
                OpenLocalRoom(code, true);
            }
            OnLobbyChanged?.Invoke();
        }

        public void CreateRoom()
        {
            string code = GenerateCode();
            if (LivePhotonConfigured)
            {
                EnsureConnected();
                NetBridge3D.Call("{\"op\":\"create\",\"code\":\"" + code + "\",\"name\":\"" + SaveData.PlayerName + "\",\"k\":" + SaveData.SelectedSkin + "}");
                StatusText = "CREATING ROOM " + code + "...";
            }
            else
            {
                OpenLocalRoom(code, false);
            }
            OnLobbyChanged?.Invoke();
        }

        public void JoinRoom(string code)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (code.Length < 4) code = GenerateCode();
            if (LivePhotonConfigured)
            {
                EnsureConnected();
                NetBridge3D.Call("{\"op\":\"join\",\"code\":\"" + code + "\",\"name\":\"" + SaveData.PlayerName + "\",\"k\":" + SaveData.SelectedSkin + "}");
                StatusText = "JOINING " + code + "...";
            }
            else
            {
                OpenLocalRoom(code, true);
            }
            OnLobbyChanged?.Invoke();
        }

        public void FillWithBots()
        {
            if (!InRoom) CreateRoom();
            string[] names = { "VOLT", "NOVA", "BLAZE", "ECHO" };
            int[] skins = { 1, 5, 2, 4 };
            int b = 0;
            for (int i = 0; i < MaxSlots; i++)
            {
                if (!Slots[i].occupied)
                {
                    Slots[i].occupied = true;
                    Slots[i].isBot = true;
                    Slots[i].actorNr = 100 + i;
                    Slots[i].name = names[b % names.Length] + " [BOT]";
                    Slots[i].ready = true;
                    Slots[i].skinIndex = skins[b % skins.Length];
                    Slots[i].botDiff = BotDifficulty.Normal;
                    b++;
                }
            }
            OnLobbyChanged?.Invoke();
        }

        public void LeaveRoom()
        {
            if (LivePhotonConfigured && ConnectedLive)
                NetBridge3D.Call("{\"op\":\"leave\"}");
            InRoom = false;
            RoomCode = "";
            ResetSlots();
            OnLobbyChanged?.Invoke();
        }

        public void CopyRoomCode()
        {
            if (!string.IsNullOrEmpty(RoomCode))
                NetBridge3D.CopyText(RoomCode);
        }

        public void RequestStartRace()
        {
            if (!InRoom) QuickMatch();
            // Ensure at least 1 opponent via bot backfill
            int count = 0;
            foreach (var s in Slots) if (s.occupied) count++;
            if (count < 2) FillWithBots();
            if (LivePhotonConfigured && ConnectedLive)
                NetBridge3D.Call("{\"op\":\"send\",\"c\":2,\"d\":\"start\",\"rel\":true}");
            OnRaceStartRequested?.Invoke();
        }

        public void SendCarState(float z, float u, float yaw, int lives, bool finished)
        {
            if (!LivePhotonConfigured || !ConnectedLive || !InRoom) return;
            _tickAccum += Time.deltaTime;
            if (_tickAccum < 0.05f) return;
            _tickAccum = 0f;
            var inv = CultureInfo.InvariantCulture;
            string payload = $"{z.ToString("0.0", inv)},{u.ToString("0.00", inv)},{yaw.ToString("0.0", inv)},{lives},{(finished ? 1 : 0)}";
            NetBridge3D.Call("{\"op\":\"send\",\"c\":" + EvTick + ",\"d\":\"" + payload + "\",\"rel\":false}");
        }

        private void OpenLocalRoom(string code, bool autoFillBots)
        {
            InRoom = true;
            IsHost = true;
            MyActorNr = 1;
            RoomCode = code;
            ResetSlots();
            Slots[0] = new OnlineSlot
            {
                occupied = true, isBot = false, actorNr = 1,
                name = SaveData.PlayerName + " (YOU)", ready = true, skinIndex = SaveData.SelectedSkin
            };
            StatusText = "ROOM " + code + " • BOT-FILL READY";
            if (autoFillBots) FillWithBots();
        }

        private void EnsureConnected()
        {
            if (_connecting) return;
            _connecting = true;
            NetBridge3D.Init();
        }

        private void Update()
        {
            if (!LivePhotonConfigured) return;
            if (_connecting && !ConnectedLive && NetBridge3D.Ready == 1)
            {
                ConnectedLive = true;
                NetBridge3D.Call("{\"op\":\"connect\",\"appId\":\"" + _appId + "\",\"ver\":\"nr3d-1\",\"region\":\"eu\"}");
            }
            if (NetBridge3D.Pending <= 0) return;

            string raw = NetBridge3D.Poll();
            if (string.IsNullOrEmpty(raw)) return;
            var wrap = JsonUtility.FromJson<PollWrap>(raw);
            if (wrap?.list == null) return;

            foreach (var ev in wrap.list)
            {
                if (ev.e == "room")
                {
                    InRoom = true;
                    RoomCode = ev.name;
                    MyActorNr = ev.me;
                    IsHost = ev.me == ev.master;
                    StatusText = "LIVE ROOM " + RoomCode;
                    ResetSlots();
                    if (ev.actors != null)
                    {
                        for (int i = 0; i < Mathf.Min(ev.actors.Length, MaxSlots); i++)
                        {
                            var a = ev.actors[i];
                            Slots[i] = new OnlineSlot { occupied = true, isBot = false, actorNr = a.nr, name = a.n, ready = a.r, skinIndex = a.k };
                        }
                    }
                    OnLobbyChanged?.Invoke();
                }
                else if (ev.e == "ev" && ev.c == EvTick && !string.IsNullOrEmpty(ev.d))
                {
                    string[] p = ev.d.Split(',');
                    var inv = CultureInfo.InvariantCulture;
                    if (p.Length >= 5 &&
                        float.TryParse(p[0], NumberStyles.Float, inv, out float z) &&
                        float.TryParse(p[1], NumberStyles.Float, inv, out float u) &&
                        float.TryParse(p[2], NumberStyles.Float, inv, out float yaw) &&
                        int.TryParse(p[3], out int lives))
                    {
                        OnRemoteTick?.Invoke(ev.a, z, u, yaw, lives, p[4] == "1");
                    }
                }
                else if (ev.e == "ev" && ev.c == 2)
                {
                    OnRaceStartRequested?.Invoke();
                }
            }
        }

        private static string GenerateCode()
        {
            char[] c = new char[5];
            for (int i = 0; i < 5; i++) c[i] = CodeChars[UnityEngine.Random.Range(0, CodeChars.Length)];
            return new string(c);
        }
    }
}
