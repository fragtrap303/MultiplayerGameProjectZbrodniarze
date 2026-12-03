using UnityEngine;

public class shootParticlesPlay : MonoBehaviour
{
    public ParticleSystem particle1;
    public ParticleSystem particle2;

    public void ShootParticles()
    {
        particle1.Emit(1);
        particle2.Emit(25);
    }

}
