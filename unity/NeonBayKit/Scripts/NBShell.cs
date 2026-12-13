using UnityEngine;

// 날아가는 포탄: 무언가에 닿으면 터짐
public class NBShell : MonoBehaviour
{
    public float radius = 7f, force = 2600f; public bool big = true;
    bool done;

    void OnCollisionEnter(Collision c)
    {
        if (done) return; done = true;
        Explode(transform.position, radius, force, big);
        Destroy(gameObject);
    }

    public static void Explode(Vector3 p, float radius, float force, bool big)
    {
        foreach (var col in Physics.OverlapSphere(p, radius))
        {
            var rb = col.attachedRigidbody; if (rb == null || rb.isKinematic) continue;
            rb.AddExplosionForce(force * Mathf.Max(1f, rb.mass / 800f), p, radius, 1.2f, ForceMode.Impulse);
        }
        var fx = new GameObject("Explosion"); fx.transform.position = p;
        var e = fx.AddComponent<NBBlast>(); e.size = big ? radius * .9f : 1.2f;
        NBWeapon.Flash(p, big ? 8f : 2f, big ? .25f : .08f);
        if (big)
        {
            var a = fx.AddComponent<AudioSource>(); a.spatialBlend = 1f; a.minDistance = 15f; a.maxDistance = 600f;
            a.clip = NBWeapon.MakeBoom(1.6f, 40f, "blast"); a.Play();
        }
    }
}
