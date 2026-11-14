using UnityEngine;

// Hasar alabilen her şeyin uyduğu sözleşme.
// C++'taki saf sanal sınıf (pure virtual / abstract base) ile aynı:
//   class IDamageable { public: virtual void TakeHit(int, Vec3, Vec3) = 0; };
public interface IDamageable
{
    void TakeHit(int damage, Vector3 point, Vector3 direction);
}
