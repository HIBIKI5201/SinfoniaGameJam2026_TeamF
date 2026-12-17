using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
///     TerrainShadow が作った影の形を ShadowCaster2D に渡すための橋渡し。
/// </summary>
[Serializable]
public class TerrainShadowProvider : ShadowShape2DProvider
{
    public override bool IsShapeSource(Component sourceComponent)
    {
        return sourceComponent is TerrainShadow;
    }

    public override void OnPersistantDataCreated(Component sourceComponent, ShadowShape2D shape2D)
    {
        if (sourceComponent is TerrainShadow terrainShadow)
        {
            terrainShadow.UpdateShadowShape(shape2D, force: true);
        }
    }

    public override void OnBeforeRender(Component sourceComponent, Bounds worldBounds, ShadowShape2D shape2D)
    {
        if (sourceComponent is TerrainShadow terrainShadow)
        {
            terrainShadow.UpdateShadowShape(shape2D, force: false);
        }
    }
}
