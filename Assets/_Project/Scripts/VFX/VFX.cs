// ============================================================================
//  VFX.cs  —  Effets de particules créés par le code (chapitre Particle System, Guide 6)
//  Burst  : une explosion d'étincelles (ramasser un objet, blessure…)
//  Aura   : des particules qui flottent en continu autour d'un objet (pages, Phase…)
//  Tous utilisent le même matériau additif : Resources/VFX/M_Particule
// ============================================================================
using UnityEngine;

public static class VFX
{
    static Material material;
    static Material Mat => material != null ? material : (material = Resources.Load<Material>("VFX/M_Particule"));

    // Une gerbe de particules qui s'éteint toute seule
    public static void Burst(Vector3 position, Color color, int count = 30, float speed = 2.5f, float size = 0.12f)
    {
        GameObject go = new GameObject("VFX_Burst");
        go.transform.position = position;
        ParticleSystem ps = Create(go, color, size);

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.gravityModifier = -0.15f;   // les étincelles montent un peu

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        ps.Play();
        Object.Destroy(go, 2.5f);
    }

    // Des particules continues (rate = particules par seconde) dans une boîte ou une sphère
    public static ParticleSystem Aura(Transform parent, Vector3 localPos, Color color, float rate,
                                      Vector3 boxSize, float size = 0.06f, float rise = 0.3f, bool play = true)
    {
        GameObject go = new GameObject("VFX_Aura");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        ParticleSystem ps = Create(go, color, size);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   // la traînée reste derrière
        main.maxParticles = 400;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = boxSize;

        var velocity = ps.velocityOverLifetime;   // elles montent doucement en ondulant
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
        velocity.y = new ParticleSystem.MinMaxCurve(rise * 0.5f, rise);
        velocity.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 0.4f;

        if (play) ps.Play();
        return ps;
    }

    static ParticleSystem Create(GameObject go, Color color, float size)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);   // on règle AVANT de jouer

        var main = ps.main;
        main.playOnAwake = false;
        main.startColor = color;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);

        // Apparition puis disparition en douceur (Color over Lifetime)
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = Mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;   // toujours face à la caméra
        return ps;
    }
}
