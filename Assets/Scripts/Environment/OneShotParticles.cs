using UnityEngine;

/// <summary>Plays its ParticleSystem once and destroys the object afterwards.</summary>
[RequireComponent(typeof(ParticleSystem))]
public class OneShotParticles : MonoBehaviour
{
    private void Start()
    {
        var ps = GetComponent<ParticleSystem>();
        ps.Play();
        float life = ps.main.duration + ps.main.startLifetime.constantMax;
        Destroy(gameObject, Mathf.Max(0.5f, life));
    }
}
