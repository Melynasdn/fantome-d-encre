// ============================================================================
//  CandleFlicker.cs  —  une bougie dont la flamme et la lumière vacillent
// ============================================================================
using UnityEngine;

// Une bougie : la lumière et la flamme vacillent (bruit de Perlin)
public class CandleFlicker : MonoBehaviour
{
    public Light candleLight;
    public Transform flame;
    float baseIntensity, seed;
    Vector3 flameScale;

    void Start()
    {
        seed = Random.value * 100f;
        if (candleLight != null) baseIntensity = candleLight.intensity;
        if (flame != null) flameScale = flame.localScale;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * 6f);   // valeur douce entre 0 et 1
        if (candleLight != null) candleLight.intensity = baseIntensity * (0.8f + 0.4f * n);
        if (flame != null) flame.localScale = new Vector3(flameScale.x, flameScale.y * (0.85f + 0.3f * n), flameScale.z);
    }
}
