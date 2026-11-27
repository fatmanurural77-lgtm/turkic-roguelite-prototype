using UnityEngine;

// Ekrandaki mızrak modeline (SpearModel) takılır. Sadece görsel:
// dürtme sırasında önce hafifçe geri çekilir, sonra ileri fırlar, sonra yumuşakça geri döner.
public class SpearViewModel : MonoBehaviour
{
    [SerializeField] private float pullBack = 0.12f;        // Hazırlıkta geri çekilme (m)
    [SerializeField] private float thrustDistance = 0.55f;  // Vuruşta ileri uzanma (m)

    private Vector3 restPos;
    private Quaternion restRot;
    private float t = -1f;                 // -1 = animasyon yok
    private float windup, active, recover;
    private float scale = 1f;      // Finisher'da daha uzağa uzan

    private void Awake()
    {
        restPos = transform.localPosition;
        restRot = transform.localRotation;
    }

    public void OnThrust(float windupTime, float activeTime, float recoverTime, float distanceScale = 1f)
    {
        scale = distanceScale;
        windup = windupTime;
        active = activeTime;
        recover = recoverTime;
        t = 0f;
    }

    private void OnDisable()
    {
        // Silah değiştirilirse yarım kalan animasyon bir sonraki sefere taşmasın
        t = -1f;
        transform.localPosition = restPos;
    }

    private void LateUpdate()
    {
        if (t < 0f) return;
        t += Time.deltaTime;

        // Parça parça tanımlı bir eğri (piecewise): her evrenin kendi formülü
        float offset;
        if (t < windup)
        {
            offset = -pullBack * (t / windup);                                   // geri çekil
        }
        else if (t < windup + active)
        {
            offset = Mathf.Lerp(-pullBack, thrustDistance, (t - windup) / active); // hızla ileri
        }
        else if (t < windup + active + recover)
        {
            float k = (t - windup - active) / recover;
            float easeOut = 1f - (1f - k) * (1f - k);                            // yavaşlayarak dön
            offset = Mathf.Lerp(thrustDistance, 0f, easeOut);
        }
        else
        {
            offset = 0f;
            t = -1f;
        }

        // Mızrağın KENDİ ekseni boyunca ileri-geri (hafif açılı dursa bile ucuna doğru gider)
        transform.localPosition = restPos + restRot * Vector3.forward * (offset * scale);
    }
}
