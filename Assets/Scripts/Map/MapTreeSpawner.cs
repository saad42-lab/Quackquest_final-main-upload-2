using System.Collections;
using System.Collections.Generic;
using Mapbox.Unity.Map;
using Mapbox.Unity.MeshGeneration.Data;
using Mapbox.VectorTile;
using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// Plants palm trees beside buildings and along street curbs, never on roofs or roads.
    /// Tile work is queued so map load does not hitch.
    /// </summary>
    public class MapTreeSpawner : MonoBehaviour
    {
        const int MaxBuildingPolys = 200;
        const int MaxWaterPolys = 10;
        const int MaxRoadStrips = 80;
        const int TilesPerFrame = 2;

        [SerializeField] Sprite[] treeSprites;
        [SerializeField] float minHeight = 7.2f;
        [SerializeField] float maxHeight = 7.2f;
        [SerializeField] int maxTreesPerTile = 8;
        [SerializeField] float minSpacing = 13f;
        [SerializeField] int nearBuildingTreesPerTile = 2;
        [SerializeField] float buildingClearance = 3.6f;
        [SerializeField] float curbOffset = 3.2f;
        [SerializeField] float treeFootprint = 2.2f;

        AbstractMap _map;
        readonly Queue<UnityTile> _queue = new Queue<UnityTile>();
        readonly HashSet<UnityTile> _queued = new HashSet<UnityTile>();
        bool _draining;

        IEnumerator Start()
        {
            LoadSpritesIfNeeded();
            while (AbstractMap.Instance == null)
                yield return null;

            _map = AbstractMap.Instance;
            _map.OnTileFinished += EnqueueTile;

            if (_map.MapVisualizer != null && _map.MapVisualizer.ActiveTiles != null)
            {
                foreach (var tile in _map.MapVisualizer.ActiveTiles.Values)
                    EnqueueTile(tile);
            }

            StartCoroutine(DrainQueue());
        }

        void OnDestroy()
        {
            _draining = false;
            if (_map != null)
                _map.OnTileFinished -= EnqueueTile;
        }

        void LoadSpritesIfNeeded()
        {
            if (treeSprites != null && treeSprites.Length > 0)
                return;

            var loaded = Resources.LoadAll<Sprite>("MapTrees");
            if (loaded == null || loaded.Length == 0)
                return;

            var palms = new List<Sprite>(loaded.Length);
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].name.StartsWith("palm"))
                    palms.Add(loaded[i]);
            }
            treeSprites = palms.Count > 0 ? palms.ToArray() : loaded;
        }

        void EnqueueTile(UnityTile tile)
        {
            if (tile == null || tile.IsRecycled)
                return;
            if (!_queued.Add(tile))
                return;
            _queue.Enqueue(tile);
        }

        IEnumerator DrainQueue()
        {
            _draining = true;
            while (_draining)
            {
                int n = 0;
                while (n < TilesPerFrame && _queue.Count > 0)
                {
                    var tile = _queue.Dequeue();
                    _queued.Remove(tile);
                    yield return null;
                    yield return null;
                    SpawnOnTile(tile);
                    n++;
                }
                yield return null;
            }
        }

        void SpawnOnTile(UnityTile tile)
        {
            if (tile == null || tile.IsRecycled)
                return;
            if (treeSprites == null || treeSprites.Length == 0)
                return;
            if (tile.VectorData == null || tile.VectorData.Data == null)
                return;

            var existing = tile.transform.Find("MapTrees");
            if (existing != null)
                Destroy(existing.gameObject);

            var root = new GameObject("MapTrees");
            root.transform.SetParent(tile.transform, false);
           // root.transform.localPosition = Vector3.zero;
            root.transform.localPosition = new Vector3(0f, 2f, 0f);
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            int seed = (tile.CanonicalTileId.Z * 73856093)
                       ^ (tile.CanonicalTileId.X * 19349663)
                       ^ (tile.CanonicalTileId.Y * 83492791);
            var rng = new System.Random(seed);

            var buildings = LoadPolygons(tile, "building", MaxBuildingPolys, true);
            var water = LoadPolygons(tile, "water", MaxWaterPolys, false);
            var roads = LoadRoads(tile);
            var buildingMeshes = CollectBuildingMeshes(tile, root.transform);

            var placed = new List<Vector3>(maxTreesPerTile);
            SampleRoadSides(tile, root.transform, buildings, water, roads, buildingMeshes, rng, placed);
            SampleNearBuildings(tile, root.transform, buildings, water, roads, buildingMeshes, rng, placed);
        }

        List<List<Vector3>> LoadPolygons(UnityTile tile, string layerName, int maxPolys, bool uniqueIds)
        {
            var result = new List<List<Vector3>>();
            VectorTileLayer layer = tile.VectorData.GetLayer(layerName);
            if (layer == null)
                return result;

            int count = Mathf.Min(layer.FeatureCount(), maxPolys);
            for (int i = 0; i < count; i++)
            {
                var feature = new VectorFeatureUnity(layer.GetFeature(i), tile, layer.Extent, uniqueIds);
                if (feature.Points == null)
                    continue;
                for (int r = 0; r < feature.Points.Count && result.Count < maxPolys; r++)
                {
                    if (feature.Points[r] != null && feature.Points[r].Count >= 3)
                        result.Add(feature.Points[r]);
                }
                if (result.Count >= maxPolys)
                    break;
            }

            return result;
        }

        List<RoadStrip> LoadRoads(UnityTile tile)
        {
            var result = new List<RoadStrip>();
            VectorTileLayer layer = tile.VectorData.GetLayer("road");
            if (layer == null)
                return result;

            int count = Mathf.Min(layer.FeatureCount(), MaxRoadStrips);
            for (int i = 0; i < count; i++)
            {
                var feature = new VectorFeatureUnity(layer.GetFeature(i), tile, layer.Extent, false);
                if (feature.Points == null)
                    continue;

                float halfWidth = RoadHalfWidth(feature.Properties);
                for (int r = 0; r < feature.Points.Count && result.Count < MaxRoadStrips; r++)
                {
                    if (feature.Points[r] != null && feature.Points[r].Count >= 2)
                        result.Add(new RoadStrip
                        {
                            Points = feature.Points[r],
                            HalfWidth = halfWidth,
                            LineSides = ShouldLineRoad(feature.Properties)
                        });
                }
                if (result.Count >= MaxRoadStrips)
                    break;
            }

            return result;
        }

        void SampleRoadSides(
            UnityTile tile,
            Transform root,
            List<List<Vector3>> buildings,
            List<List<Vector3>> water,
            List<RoadStrip> roads,
            List<Bounds> buildingMeshes,
            System.Random rng,
            List<Vector3> placed)
        {
            float step = minSpacing;
            for (int r = 0; r < roads.Count && placed.Count < maxTreesPerTile; r++)
            {
                var road = roads[r];
                if (!road.LineSides || road.Points == null || road.Points.Count < 2)
                    continue;

                float carry = (float)rng.NextDouble() * step;
                for (int i = 0; i < road.Points.Count - 1 && placed.Count < maxTreesPerTile; i++)
                {
                    Vector3 a = road.Points[i];
                    Vector3 b = road.Points[i + 1];
                    float dx = b.x - a.x;
                    float dz = b.z - a.z;
                    float len = Mathf.Sqrt(dx * dx + dz * dz);
                    if (len < 0.8f)
                        continue;

                    Vector3 perp = new Vector3(-dz / len, 0f, dx / len);
                    float dist = carry;
                    float offset = road.HalfWidth + curbOffset;
                    while (dist <= len && placed.Count < maxTreesPerTile)
                    {
                        float t = dist / len;
                        Vector3 onRoad = new Vector3(a.x + dx * t, 0f, a.z + dz * t);
                        Vector3 pL = onRoad + perp * offset;
                        Vector3 pR = onRoad - perp * offset;
                        Vector3 p = default;
                        bool ok = false;
                        if (CanPlaceBeside(tile, pL, buildings, water, roads, buildingMeshes, placed))
                        {
                            p = pL;
                            ok = true;
                        }
                        else if (CanPlaceBeside(tile, pR, buildings, water, roads, buildingMeshes, placed))
                        {
                            p = pR;
                            ok = true;
                        }
                        if (ok)
                        {
                            PlaceTree(tile, root, p, rng);
                            placed.Add(p);
                        }
                        dist += step;
                    }
                    carry = dist - len;
                    if (carry < 0f)
                        carry = 0f;
                }
            }
        }

        void SampleNearBuildings(
            UnityTile tile,
            Transform root,
            List<List<Vector3>> buildings,
            List<List<Vector3>> water,
            List<RoadStrip> roads,
            List<Bounds> buildingMeshes,
            System.Random rng,
            List<Vector3> placed)
        {
            int wanted = nearBuildingTreesPerTile;
            if (wanted <= 0 || buildings == null)
                return;

            float offset = 4.5f;
            int got = 0;
            for (int b = 0; b < buildings.Count && got < wanted && placed.Count < maxTreesPerTile; b++)
            {
                var ring = buildings[b];
                if (ring == null || ring.Count < 3)
                    continue;

                Vector3 center = PolyCenter(ring);
                int start = rng.Next(ring.Count);
                for (int n = 0; n < ring.Count && got < wanted && placed.Count < maxTreesPerTile; n++)
                {
                    int i = (start + n) % ring.Count;
                    int j = (i + 1) % ring.Count;
                    Vector3 a = ring[i];
                    Vector3 c = ring[j];
                    float dx = c.x - a.x;
                    float dz = c.z - a.z;
                    float len = Mathf.Sqrt(dx * dx + dz * dz);
                    if (len < 2.2f)
                        continue;

                    Vector3 mid = new Vector3(a.x + dx * 0.5f, 0f, a.z + dz * 0.5f);
                    Vector3 outward = mid - center;
                    outward.y = 0f;
                    if (outward.sqrMagnitude < 0.04f)
                    {
                        outward = new Vector3(-dz / len, 0f, dx / len);
                        if (Contains(ring, mid + outward))
                            outward = -outward;
                    }
                    else
                    {
                        outward.Normalize();
                    }

                    Vector3 p = mid + outward * offset;
                    if (Contains(ring, p))
                        continue;
                    if (!CanPlaceBeside(tile, p, buildings, water, roads, buildingMeshes, placed))
                        continue;

                    PlaceTree(tile, root, p, rng);
                    placed.Add(p);
                    got++;
                    break;
                }
            }
        }

        bool CanPlaceBeside(
            UnityTile tile,
            Vector3 p,
            List<List<Vector3>> buildings,
            List<List<Vector3>> water,
            List<RoadStrip> roads,
            List<Bounds> buildingMeshes,
            List<Vector3> placed)
        {
            if (TooClose(placed, p, minSpacing))
                return false;
            if (InsideAny(water, p))
                return false;
            if (OnRoadSurface(roads, p))
                return false;
            if (OnBuildingFootprint(tile, p, buildings, buildingMeshes))
                return false;
            return true;
        }

        bool OnBuildingFootprint(UnityTile tile, Vector3 p, List<List<Vector3>> buildings, List<Bounds> meshes)
        {
            float r = treeFootprint;
            if (InsideAny(buildings, p)
                || InsideAny(buildings, p + new Vector3(r, 0f, 0f))
                || InsideAny(buildings, p + new Vector3(-r, 0f, 0f))
                || InsideAny(buildings, p + new Vector3(0f, 0f, r))
                || InsideAny(buildings, p + new Vector3(0f, 0f, -r)))
                return true;

            if (HitsBuilding(buildings, p, buildingClearance))
                return true;

            float pad = 1.4f;
            return HitsBuildingMesh(tile, p, meshes, pad)
                || HitsBuildingMesh(tile, p + new Vector3(r, 0f, 0f), meshes, pad)
                || HitsBuildingMesh(tile, p + new Vector3(-r, 0f, 0f), meshes, pad)
                || HitsBuildingMesh(tile, p + new Vector3(0f, 0f, r), meshes, pad)
                || HitsBuildingMesh(tile, p + new Vector3(0f, 0f, -r), meshes, pad);
        }

        static bool OnRoadSurface(List<RoadStrip> roads, Vector3 p)
        {
            for (int i = 0; i < roads.Count; i++)
            {
                float limit = roads[i].HalfWidth + 1.4f;
                if (DistToRingSqr(roads[i].Points, p, false) < limit * limit)
                    return true;
            }
            return false;
        }

        static bool ShouldLineRoad(Dictionary<string, object> properties)
        {
            string cls = ReadProp(properties, "class");
            switch (cls)
            {
                case "street":
                case "primary":
                case "secondary":
                case "tertiary":
                case "minor":
                case "service":
                case "primary_link":
                case "secondary_link":
                case "tertiary_link":
                    return true;
                default:
                    return false;
            }
        }

        List<Bounds> CollectBuildingMeshes(UnityTile tile, Transform treesRoot)
        {
            var list = new List<Bounds>();
            var renderers = tile.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (mr == null || mr.gameObject == tile.gameObject)
                    continue;
                if (mr.transform == treesRoot || mr.transform.IsChildOf(treesRoot))
                    continue;

                Bounds b = mr.bounds;
                if (b.size.y < 1.5f)
                    continue;
                // Merged city meshes cover streets too; only use compact building boxes.
                if (b.size.x > 36f || b.size.z > 36f)
                    continue;

                list.Add(b);
            }
            return list;
        }

        static bool HitsBuildingMesh(UnityTile tile, Vector3 localPos, List<Bounds> meshes, float pad)
        {
            if (meshes == null || meshes.Count == 0)
                return false;

            Vector3 world = tile.transform.TransformPoint(localPos);
            for (int i = 0; i < meshes.Count; i++)
            {
                Bounds b = meshes[i];
                if (world.x >= b.min.x - pad && world.x <= b.max.x + pad
                    && world.z >= b.min.z - pad && world.z <= b.max.z + pad)
                    return true;
            }
            return false;
        }

        static bool HitsBuilding(List<List<Vector3>> buildings, Vector3 p, float clearance)
        {
            if (InsideAny(buildings, p) || NearPolygon(buildings, p, clearance))
                return true;

            float o = clearance * 0.7f;
            return InsideAny(buildings, p + new Vector3(o, 0f, 0f))
                || InsideAny(buildings, p + new Vector3(-o, 0f, 0f))
                || InsideAny(buildings, p + new Vector3(0f, 0f, o))
                || InsideAny(buildings, p + new Vector3(0f, 0f, -o));
        }

        void PlaceTree(UnityTile tile, Transform root, Vector3 localPos, System.Random rng)
        {
            float scaledX = (float)(tile.Rect.Size.x * tile.TileScale);
            float scaledY = (float)(tile.Rect.Size.y * tile.TileScale);
            float nx = (localPos.x + scaledX * 0.5f) / scaledX;
            float nz = (localPos.z + scaledY * 0.5f) / scaledY;
            float y = tile.QueryHeightData(nx, nz) + 0.04f;

            var sprite = treeSprites[rng.Next(treeSprites.Length)];
            float height = minHeight + (float)rng.NextDouble() * (maxHeight - minHeight);
            MapTreeBillboard.Create(root, sprite, new Vector3(localPos.x, y, localPos.z), height);
        }

        static string ReadProp(Dictionary<string, object> properties, string key)
        {
            if (!properties.ContainsKey(key) || properties[key] == null)
                return string.Empty;
            return properties[key].ToString().ToLowerInvariant();
        }

        static Vector3 PolyCenter(List<Vector3> ring)
        {
            float x = 0f;
            float z = 0f;
            int n = ring.Count;
            for (int i = 0; i < n; i++)
            {
                x += ring[i].x;
                z += ring[i].z;
            }
            return new Vector3(x / n, 0f, z / n);
        }

        static bool Contains(List<Vector3> ring, Vector3 p)
        {
            bool inside = false;
            for (int i = 0, j = ring.Count - 1; i < ring.Count; j = i++)
            {
                float zi = ring[i].z;
                float zj = ring[j].z;
                if ((zi > p.z) == (zj > p.z))
                    continue;
                float xi = ring[i].x;
                float xj = ring[j].x;
                if (p.x < (xj - xi) * (p.z - zi) / ((zj - zi) + 0.00001f) + xi)
                    inside = !inside;
            }
            return inside;
        }

        static bool InsideAny(List<List<Vector3>> polys, Vector3 p)
        {
            for (int i = 0; i < polys.Count; i++)
            {
                if (Contains(polys[i], p))
                    return true;
            }
            return false;
        }

        static bool NearPolygon(List<List<Vector3>> polys, Vector3 p, float clearance)
        {
            float minSqr = clearance * clearance;
            for (int i = 0; i < polys.Count; i++)
            {
                if (DistToRingSqr(polys[i], p, true) < minSqr)
                    return true;
            }
            return false;
        }

        static float DistToRingSqr(List<Vector3> pts, Vector3 p, bool closed)
        {
            float best = float.MaxValue;
            int last = pts.Count - 1;
            for (int i = 0; i < last; i++)
            {
                float d = DistToSegmentSqr(pts[i], pts[i + 1], p);
                if (d < best)
                    best = d;
            }
            if (closed && pts.Count > 2)
            {
                float d = DistToSegmentSqr(pts[last], pts[0], p);
                if (d < best)
                    best = d;
            }
            return best;
        }

        static float DistToSegmentSqr(Vector3 a, Vector3 b, Vector3 p)
        {
            float dx = b.x - a.x;
            float dz = b.z - a.z;
            float lenSqr = dx * dx + dz * dz;
            float t = 0f;
            if (lenSqr > 0.0001f)
                t = Mathf.Clamp01(((p.x - a.x) * dx + (p.z - a.z) * dz) / lenSqr);
            float ex = p.x - (a.x + t * dx);
            float ez = p.z - (a.z + t * dz);
            return ex * ex + ez * ez;
        }

        static float RoadHalfWidth(Dictionary<string, object> properties)
        {
            string cls = ReadProp(properties, "class");
            switch (cls)
            {
                case "motorway":
                case "trunk":
                case "motorway_link":
                case "trunk_link":
                    return 4.4f;
                case "primary":
                case "primary_link":
                    return 3.6f;
                case "secondary":
                case "tertiary":
                case "street":
                case "service":
                case "pedestrian":
                case "minor":
                    return 3.2f;
                case "path":
                case "track":
                case "footway":
                case "cycleway":
                    return 1.8f;
                default:
                    return 3.2f;
            }
        }

        struct RoadStrip
        {
            public List<Vector3> Points;
            public float HalfWidth;
            public bool LineSides;
        }

        static bool TooClose(List<Vector3> placed, Vector3 p, float minDist)
        {
            float minSqr = minDist * minDist;
            for (int i = 0; i < placed.Count; i++)
            {
                float dx = placed[i].x - p.x;
                float dz = placed[i].z - p.z;
                if (dx * dx + dz * dz < minSqr)
                    return true;
            }
            return false;
        }
    }
}
