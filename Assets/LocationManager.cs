using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LocationManager : MonoBehaviour
{
    [Serializable]
    public class Poi
    {
        public int id;
        public double latitude, longitude, radius;
        public Color color;
    }

    [Serializable]
    class Database
    {
        public List<Poi> items = new();
    }

    const string Key = "ArLab5.POIs";
    const int NearestCount = 3;
    const double Visibility = 150;
    Database data;
    double latitude, longitude;

    public bool HasPosition { get; private set; }
    public (Poi poi, double meters)[] Nearby { get; private set; } = Array.Empty<(Poi, double)>();
    public Poi Active { get; private set; }
    public event Action<Poi> ActiveChanged;

    void Start()
    {
        data = PlayerPrefs.HasKey(Key)
            ? JsonUtility.FromJson<Database>(PlayerPrefs.GetString(Key))
            : new Database();
#if UNITY_EDITOR
        SetPosition(47.23, 39.72);
#else
        Input.location.Start(5, 2);
#endif
    }

#if UNITY_EDITOR
    public bool Away { get; private set; }

    public void TogglePosition()
    {
        Away = !Away;
        SetPosition(47.23 + (Away ? 60.0 / 111195 : 0), 39.72);
    }
#else
    void Update()
    {
        if (Input.location.status != LocationServiceStatus.Running)
        {
            if (HasPosition)
            {
                HasPosition = false;
                Nearby = Array.Empty<(Poi, double)>();
                SetActive(null);
            }
            return;
        }

        var fix = Input.location.lastData;
        if (!HasPosition || fix.latitude != latitude || fix.longitude != longitude)
            SetPosition(fix.latitude, fix.longitude);
    }

    void OnDestroy() => Input.location.Stop();
#endif

    void SetPosition(double lat, double lon)
    {
        HasPosition = true;
        latitude = lat;
        longitude = lon;
        Refresh();
    }

    public void AddHere()
    {
        if (!HasPosition)
            return;

        data.items.Insert(0, new Poi
        {
            id = data.items.Count + 1, latitude = latitude, longitude = longitude, radius = 20,
            color = data.items.Count % 2 == 0 ? new Color(0.055f, 0.6f, 0.89f) : new Color(1f, 0.4f, 0.08f)
        });
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        Refresh();
    }

    void Refresh()
    {
        Nearby = data.items
            .Select(p => (poi: p, meters: Haversine(latitude, longitude, p.latitude, p.longitude)))
            .Where(x => x.meters <= Visibility)
            .OrderBy(x => x.meters)
            .Take(NearestCount)
            .ToArray();
        SetActive(Nearby.FirstOrDefault(x => x.meters <= x.poi.radius).poi);
    }

    void SetActive(Poi next)
    {
        if (Active == next)
            return;
        Active = next;
        ActiveChanged?.Invoke(next);
    }

    public static double Haversine(double lat1, double lon1, double lat2, double lon2)
    {
        const double rad = Math.PI / 180;
        double dy = Math.Sin((lat2 - lat1) * rad / 2);
        double dx = Math.Sin((lon2 - lon1) * rad / 2);
        double a = dy * dy + Math.Cos(lat1 * rad) * Math.Cos(lat2 * rad) * dx * dx;
        return 2 * 6371000 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }
}
