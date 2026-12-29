using UnityEngine;

public class PickupEffect : MonoBehaviour
{
    [SerializeField] private ParticleSystem effect;
    public void Play(Vector3 position)
    {
        if (effect != null) Instantiate(effect, position, Quaternion.identity).Play();
    }
}
