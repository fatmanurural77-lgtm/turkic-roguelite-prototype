using UnityEngine;

// Ekrandaki yay modeline (BowModel) takılır. Sadece görsel:
// - Kiriş iki parçadan oluşur ve uçlardan okun arkasına doğru V şeklinde gerilir
// - Yay gerildikçe yüze yaklaşır ve hafifçe yatar, tam gerilimde titrer
// - Bırakınca öne sıçrar
public class BowViewModel : MonoBehaviour
{
    [Header("Bağlantı noktaları (boş bırakılırsa isimle bulunur)")]
    [SerializeField] private Transform tipTop;        // "TipTop"     — üst siyahın ucu
    [SerializeField] private Transform tipBottom;     // "TipBottom"  — alt siyahın ucu
    [SerializeField] private Transform stringTop;     // "StringTop"  — kirişin üst yarısı (ince küp)
    [SerializeField] private Transform stringBottom;  // "StringBottom"
    [SerializeField] private Transform nockedArrow;   // "NockedArrow"

    [Header("Kiriş")]
    [SerializeField] private float stringThickness = 0.006f;
    [SerializeField] private float stringPull = 0.25f;   // Tam gerilimde okun arkası ne kadar geri gelsin (m)

    [Header("Germe")]
    [SerializeField] private float bowPullBack = 0.04f;  // Yay ne kadar yüze yaklaşsın (m)
    [SerializeField] private float drawTilt = 6f;        // Gerdikçe yatma açısı (derece)
    [SerializeField] private float fullDrawTremble = 0.003f;

    [Header("Bırakma")]
    [SerializeField] private float releaseKick = 0.05f;
    [SerializeField] private float returnSharpness = 14f;

    private Vector3 restPos;
    private Quaternion restRot;
    private Vector3 nockRest;      // Dinlenirken okun kirişe değdiği nokta (iki ucun ortası)
    private Vector3 arrowOffset;   // Ok merkezinin nock noktasına göre konumu
    private float draw;
    private bool ready;
    private float kick;

    private void Awake()
    {
        if (tipTop == null)       tipTop       = transform.Find("TipTop");
        if (tipBottom == null)    tipBottom    = transform.Find("TipBottom");
        if (stringTop == null)    stringTop    = transform.Find("StringTop");
        if (stringBottom == null) stringBottom = transform.Find("StringBottom");
        if (nockedArrow == null)  nockedArrow  = transform.Find("NockedArrow");

        if (tipTop == null || tipBottom == null)
            Debug.LogWarning("BowViewModel: TipTop / TipBottom bulunamadı (BowModel'in doğrudan child'ı olmalı).", this);

        restPos = transform.localPosition;
        restRot = transform.localRotation;

        if (tipTop != null && tipBottom != null)
            nockRest = (tipTop.localPosition + tipBottom.localPosition) * 0.5f;

        // Ok, sahnede nasıl yerleştirildiyse o konumu nock noktasına göre hatırla
        if (nockedArrow != null) arrowOffset = nockedArrow.localPosition - nockRest;
    }

    public void SetDraw(float draw01, bool arrowReady)
    {
        draw = draw01;
        ready = arrowReady;
    }

    public void OnRelease()
    {
        kick = 1f;
    }

    private void LateUpdate()
    {
        kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-returnSharpness * Time.deltaTime));

        // --- Yayın kendisi ---
        Vector3 tremble = draw >= 1f ? Random.insideUnitSphere * fullDrawTremble : Vector3.zero;
        transform.localPosition = restPos
                                + Vector3.back * (bowPullBack * draw)
                                + Vector3.forward * (releaseKick * kick)
                                + tremble;
        transform.localRotation = restRot * Quaternion.Euler(0f, 0f, -drawTilt * draw);

        if (tipTop == null || tipBottom == null) return;

        // --- Kiriş: uçlar sabit, sadece orta nokta (nock) geri çekilir -> V şekli ---
        Vector3 nock = nockRest + Vector3.back * (stringPull * draw);
        PlaceSegment(stringTop,    tipTop.localPosition, nock);
        PlaceSegment(stringBottom, nock, tipBottom.localPosition);

        if (nockedArrow != null)
        {
            nockedArrow.gameObject.SetActive(ready);
            nockedArrow.localPosition = nock + arrowOffset;
        }
    }

    // İnce bir küpü a ile b noktaları arasına "çizgi" gibi yerleştirir.
    // Küpün uzun ekseni Z: ortaya koy, Z'yi a->b yönüne çevir, Z ölçeğini mesafe kadar yap.
    private void PlaceSegment(Transform segment, Vector3 a, Vector3 b)
    {
        if (segment == null) return;
        Vector3 d = b - a;
        segment.localPosition = (a + b) * 0.5f;
        // "up" vektörü d'ye paralel olmamalı. Kiriş YZ düzleminde, yani X ekseni her zaman diktir.
        segment.localRotation = Quaternion.LookRotation(d, Vector3.right);
        segment.localScale = new Vector3(stringThickness, stringThickness, d.magnitude);
    }
}
