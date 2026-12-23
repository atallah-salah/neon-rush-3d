using System.Collections.Generic;
using UnityEngine;

namespace NeonRush3D
{
    public enum PickupKind
    {
        None = 0,
        Shield = 1,
        Magnet = 2,
        SlowMo = 3,
        DoubleScore = 4
    }

    /// Glowing 3D spinning coins placed along racing lines + 3D neon pickups (Shield, Magnet, Slow-Mo).
    public class Collectibles3D : MonoBehaviour
    {
        private RoadTrack3D _road;

        private struct CoinItem
        {
            public Transform tr;
            public float z;
            public float u;
            public bool active;
            public bool pulled;
        }

        private struct PickupItem
        {
            public Transform tr;
            public MeshRenderer mr;
            public float z;
            public float u;
            public PickupKind kind;
            public bool active;
        }

        private readonly List<CoinItem> _coins = new List<CoinItem>();
        private readonly List<PickupItem> _pickups = new List<PickupItem>();

        private Material _coinMat;
        private Material _shieldMat;
        private Material _magnetMat;
        private Material _slowMat;
        private Material _doubleMat;

        private float _nextCoinClusterZ;
        private float _nextPickupZ;

        public void Initialize(RoadTrack3D road)
        {
            _road = road;
            var carShader = Resources.Load<Shader>("Shaders/SynthCarBody") ?? Shader.Find("NeonRush3D/SynthCarBody");

            _coinMat = new Material(carShader);
            _coinMat.SetColor("_BodyColor", new Color(1.0f, 0.78f, 0.12f, 1f));
            _coinMat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.55f, 1f));
            _coinMat.SetColor("_TopSpecColor", new Color(1.0f, 1.0f, 0.85f, 1f));
            _coinMat.SetFloat("_Emissive", 0.55f);

            _shieldMat = new Material(carShader);
            _shieldMat.SetColor("_BodyColor", new Color(0.08f, 0.88f, 1.0f, 1f));
            _shieldMat.SetColor("_RimColor", new Color(0.6f, 1.0f, 1.0f, 1f));
            _shieldMat.SetFloat("_Emissive", 0.65f);

            _magnetMat = new Material(carShader);
            _magnetMat.SetColor("_BodyColor", new Color(1.0f, 0.15f, 0.85f, 1f));
            _magnetMat.SetColor("_RimColor", new Color(1.0f, 0.65f, 1.0f, 1f));
            _magnetMat.SetFloat("_Emissive", 0.65f);

            _slowMat = new Material(carShader);
            _slowMat.SetColor("_BodyColor", new Color(0.68f, 0.35f, 1.0f, 1f));
            _slowMat.SetColor("_RimColor", new Color(0.88f, 0.65f, 1.0f, 1f));
            _slowMat.SetFloat("_Emissive", 0.65f);

            _doubleMat = new Material(carShader);
            _doubleMat.SetColor("_BodyColor", new Color(1.0f, 0.84f, 0.16f, 1f));
            _doubleMat.SetColor("_RimColor", new Color(1.0f, 0.96f, 0.65f, 1f));
            _doubleMat.SetFloat("_Emissive", 0.75f);

            // Pool 36 coins
            for (int i = 0; i < 36; i++)
            {
                var go = MeshUtil.CreateMeshObj("Coin_" + i, MeshUtil.Cylinder, _coinMat, transform);
                go.transform.localScale = new Vector3(0.95f, 0.24f, 0.95f);
                go.SetActive(false);
                _coins.Add(new CoinItem { tr = go.transform, active = false });
            }

            // Pool 6 pickups
            for (int i = 0; i < 6; i++)
            {
                var go = MeshUtil.CreateMeshObj("Pickup_" + i, MeshUtil.Cube, _shieldMat, transform);
                go.transform.localScale = new Vector3(1.15f, 1.15f, 1.15f);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = _shieldMat;
                go.SetActive(false);
                _pickups.Add(new PickupItem { tr = go.transform, mr = mr, active = false });
            }
        }

        public void ResetRun(float startZ)
        {
            for (int i = 0; i < _coins.Count; i++)
            {
                var c = _coins[i];
                c.active = false;
                c.pulled = false;
                c.tr.gameObject.SetActive(false);
                _coins[i] = c;
            }
            for (int i = 0; i < _pickups.Count; i++)
            {
                var p = _pickups[i];
                p.active = false;
                p.tr.gameObject.SetActive(false);
                _pickups[i] = p;
            }

            _nextCoinClusterZ = startZ + 42f;
            _nextPickupZ = startZ + 125f;
            SpawnAhead(startZ);
        }

        public void UpdateAndCollect(Vector3 carPos, float carZ, bool magnetActive,
            System.Action onCoinCollected, System.Action<PickupKind> onPickupCollected)
        {
            SpawnAhead(carZ);

            float dt = Time.deltaTime;
            float spinY = 175f * Time.time;

            // Update coins
            for (int i = 0; i < _coins.Count; i++)
            {
                var c = _coins[i];
                if (!c.active) continue;

                if (c.z < carZ - 12f)
                {
                    c.active = false;
                    c.tr.gameObject.SetActive(false);
                    _coins[i] = c;
                    continue;
                }

                Vector3 pos = c.tr.position;
                float distToCar = Vector3.Distance(pos, carPos + Vector3.up * 0.7f);

                if (magnetActive && distToCar < 18f)
                {
                    c.pulled = true;
                    pos = Vector3.MoveTowards(pos, carPos + Vector3.up * 0.7f, 48f * dt);
                    c.tr.position = pos;
                    distToCar = Vector3.Distance(pos, carPos + Vector3.up * 0.7f);
                }
                else
                {
                    pos.y = 0.88f + 0.18f * Mathf.Sin(Time.time * 3.8f + c.z * 0.25f);
                    c.tr.position = pos;
                }

                c.tr.rotation = Quaternion.Euler(90f, spinY + c.z * 12f, 0f);

                if (distToCar < 2.25f)
                {
                    c.active = false;
                    c.tr.gameObject.SetActive(false);
                    onCoinCollected?.Invoke();
                }

                _coins[i] = c;
            }

            // Update pickups
            for (int i = 0; i < _pickups.Count; i++)
            {
                var p = _pickups[i];
                if (!p.active) continue;

                if (p.z < carZ - 12f)
                {
                    p.active = false;
                    p.tr.gameObject.SetActive(false);
                    _pickups[i] = p;
                    continue;
                }

                Vector3 pos = p.tr.position;
                pos.y = 1.15f + 0.25f * Mathf.Sin(Time.time * 3.2f + p.z);
                p.tr.position = pos;
                p.tr.rotation = Quaternion.Euler(45f + Time.time * 65f, Time.time * 120f, 35f);

                float distToCar = Vector3.Distance(pos, carPos + Vector3.up * 0.7f);
                if (distToCar < 2.5f)
                {
                    var kind = p.kind;
                    p.active = false;
                    p.tr.gameObject.SetActive(false);
                    onPickupCollected?.Invoke(kind);
                }

                _pickups[i] = p;
            }
        }

        private void SpawnAhead(float carZ)
        {
            while (_nextCoinClusterZ < carZ + 220f)
            {
                float laneU = Random.Range(-0.58f, 0.58f);
                int count = Random.Range(4, 7);
                for (int k = 0; k < count; k++)
                {
                    float z = _nextCoinClusterZ + k * 5.2f;
                    SpawnCoin(z, laneU);
                }
                _nextCoinClusterZ += Random.Range(46f, 68f);
            }

            while (_nextPickupZ < carZ + 220f)
            {
                float laneU = Random.Range(-0.48f, 0.48f);
                PickupKind kind = (PickupKind)Random.Range(1, 5);
                SpawnPickup(_nextPickupZ, laneU, kind);
                _nextPickupZ += Random.Range(115f, 165f);
            }
        }

        private void SpawnCoin(float z, float u)
        {
            for (int i = 0; i < _coins.Count; i++)
            {
                if (_coins[i].active) continue;
                var c = _coins[i];
                c.active = true;
                c.pulled = false;
                c.z = z;
                c.u = u;
                float cx = _road.GetCenterX(z);
                float hw = _road.GetHalfWidth(z);
                c.tr.position = new Vector3(cx + u * hw, 0.9f, z);
                c.tr.gameObject.SetActive(true);
                _coins[i] = c;
                return;
            }
        }

        private void SpawnPickup(float z, float u, PickupKind kind)
        {
            for (int i = 0; i < _pickups.Count; i++)
            {
                if (_pickups[i].active) continue;
                var p = _pickups[i];
                p.active = true;
                p.z = z;
                p.u = u;
                p.kind = kind;
                p.mr.sharedMaterial = kind == PickupKind.Shield ? _shieldMat : (kind == PickupKind.Magnet ? _magnetMat : (kind == PickupKind.DoubleScore ? _doubleMat : _slowMat));
                float cx = _road.GetCenterX(z);
                float hw = _road.GetHalfWidth(z);
                p.tr.position = new Vector3(cx + u * hw, 1.15f, z);
                p.tr.gameObject.SetActive(true);
                _pickups[i] = p;
                return;
            }
        }
    }
}
