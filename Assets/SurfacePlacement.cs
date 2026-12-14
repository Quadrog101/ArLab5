using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class SurfacePlacement : MonoBehaviour
{
    [SerializeField] LocationManager locations;
    [SerializeField] ARPlaneManager planes;
    [SerializeField] ARRaycastManager raycasts;
    [SerializeField] ARAnchorManager anchors;
    [SerializeField] GameObject cube;
    readonly List<ARRaycastHit> hits = new();
    LocationManager.Poi active;

    void OnEnable() => locations.ActiveChanged += ChangeZone;
    void OnDisable() => locations.ActiveChanged -= ChangeZone;

    void ChangeZone(LocationManager.Poi poi)
    {
        active = poi;
        planes.enabled = poi != null;
        planes.SetTrackablesActive(poi != null);
    }

    public async void Place(Vector2 point)
    {
        if (active == null || !raycasts.Raycast(point, hits, TrackableType.PlaneWithinPolygon))
            return;

        // Якорь в точке попадания остаётся и после остановки поиска плоскостей.
        var zone = active;
        var result = await anchors.TryAddAnchorAsync(hits[0].pose);
        if (!result.status.IsSuccess())
            return;

        if (zone != active)
        {
            anchors.TryRemoveAnchor(result.value);
            return;
        }

        var model = Instantiate(cube, result.value.transform);
        model.GetComponent<Renderer>().material.color = zone.color;
    }
}
