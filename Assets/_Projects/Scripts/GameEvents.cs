using System;
using UnityEngine;

// Oyundaki önemli anların merkezi "duyuru panosu" (event bus).
// Olayı yaratan (ör. Arrow) kimin dinlediğini bilmez; dinleyen (ör. BuffEffects, ileride görevler)
// olayı kimin yarattığını bilmez. İkisi sadece buradaki olayı tanır.
// C++ benzetmesi: global bir std::vector<std::function<void(...)>> listesi; Raise = hepsini çağır.
public static class GameEvents
{
    public static event Action<ArrowHitInfo> ArrowHit;          // Ok bir hedefe isabet etti
    public static event Action<EnemyBase, Vector3> EnemyKilled; // Bir düşman öldü (neyle olursa olsun)
    public static event Action PlayerDashed;                    // Oyuncu dash attı
    public static event Action<int> PlayerDamaged;              // Oyuncu hasar aldı (miktar)
    public static event Action RoomCleared;                     // Oda temizlendi
    public static event Action PlayerDied;                      // Oyuncu öldü

    public static void RaiseArrowHit(ArrowHitInfo info)              => ArrowHit?.Invoke(info);
    public static void RaiseEnemyKilled(EnemyBase enemy, Vector3 at) => EnemyKilled?.Invoke(enemy, at);
    public static void RaisePlayerDashed()                           => PlayerDashed?.Invoke();
    public static void RaisePlayerDamaged(int amount)                => PlayerDamaged?.Invoke(amount);
    public static void RaiseRoomCleared()                            => RoomCleared?.Invoke();
    public static void RaisePlayerDied()                             => PlayerDied?.Invoke();

    // Static event'ler sahneler arası (ve Domain Reload kapalıysa Play oturumları arası) yaşar.
    // Her Play başında aboneleri temizle: ölü objelere bağlı "sarkık" abonelikler kalmasın.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ArrowHit = null;
        EnemyKilled = null;
        PlayerDashed = null;
        PlayerDamaged = null;
        RoomCleared = null;
        PlayerDied = null;
    }
}

// Ok isabetinin tüm bilgisi tek pakette (C++: POD struct). struct = değer tipi, kopyalanarak taşınır.
public struct ArrowHitInfo
{
    public IDamageable Target;
    public Collider Collider;
    public Vector3 Point;
    public Vector3 Direction;
    public int Damage;
    public bool IsPerfect;    // Tam gerilimle atılmış ok mu?
    public bool IsRicochet;   // Börü Sürüsü'nün sektirdiği ok mu?
    public bool Killed;       // Bu isabet hedefi öldürdü mü?
    public bool IsHeadshot;   // Kafadan mı vurdu?
}
