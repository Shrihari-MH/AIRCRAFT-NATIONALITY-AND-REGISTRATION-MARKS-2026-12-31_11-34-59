using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Step 3 (country selector): drops a pulsing pin marker on the world map at the
/// selected country, with a small "NAME · CODE" label above it.
///
/// The marker is created as a child of the map Image (World space/map/Image), so it
/// is only visible while the map is visible. Positions come from each country's
/// latitude/longitude, converted with a projection fitted to the map image
/// (Aircraft_Registration_Prefixes_Map_of_the_World_2026, 10066 x 5177 px).
///
/// CountrySelector adds this component automatically if it is missing; add it to the
/// CountrySelector GameObject yourself to tweak sizes and colours in the Inspector.
/// </summary>
public class CountryMapHighlighter : MonoBehaviour
{
    // =========================================================
    // INSPECTOR
    // =========================================================

    [Header("Map")]
    [Tooltip("The world map Image. Leave empty to find it automatically by its sprite.")]
    [SerializeField] private Image mapImage;

    [Header("Marker Size (map local units, map is ~6.4 wide)")]
    [SerializeField] private float markerDiameter = 0.09f;
    [SerializeField] private float pulseMaxScale = 2.4f;
    [SerializeField] private float pulseDuration = 1.4f;

    [Header("Marker Colours")]
    [SerializeField] private Color ringColor = new Color(0.12f, 0.78f, 0.95f, 1f);   // cockpit cyan
    [SerializeField] private Color glowColor = new Color(0.12f, 0.78f, 0.95f, 0.35f);
    [SerializeField] private Color dotColor = new Color(0.04f, 0.16f, 0.32f, 1f);

    [Header("Label")]
    [SerializeField] private bool showLabel = true;
    [SerializeField] private float labelFontSize = 0.05f;
    [SerializeField] private Color labelColor = new Color(0.04f, 0.16f, 0.32f, 1f);
    [SerializeField] private TMP_FontAsset labelFont;

    [Header("Pop-in Animation")]
    [SerializeField] private float popDuration = 0.35f;

    // =========================================================
    // PROJECTION (fitted to the map image, see class summary)
    // u = U0 + U1 * lon            (0..1 across the image)
    // yPx = Y0 + Y1*lat + Y2*lat^2 + Y3*lat^3   (pixels from the top)
    // =========================================================

    private const float MapPixelHeight = 5177f;
    private const float U0 = 0.469599f;
    private const float U1 = 2.827195e-3f;
    private const float Y0 = 2597.237f;
    private const float Y1 = -32.74352f;
    private const float Y2 = -1.301068e-3f;
    private const float Y3 = 3.994337e-4f;

    // Country name (as listed in CountrySelector) -> (latitude, longitude)
    private static readonly Dictionary<string, Vector2> CountryLatLon = new Dictionary<string, Vector2>
    {
        { "AFGHANISTAN", new Vector2(33.9f, 67.7f) }, { "ALBANIA", new Vector2(41.1f, 20.0f) },
        { "ALGERIA", new Vector2(28.0f, 2.6f) }, { "ANDORRA", new Vector2(42.5f, 1.6f) },
        { "ANGOLA", new Vector2(-12.3f, 17.5f) }, { "ARGENTINA", new Vector2(-34.0f, -64.0f) },
        { "ARMENIA", new Vector2(40.1f, 45.0f) }, { "AUSTRALIA", new Vector2(-25.3f, 134.0f) },
        { "AUSTRIA", new Vector2(47.6f, 14.1f) }, { "AZERBAIJAN", new Vector2(40.3f, 47.6f) },
        { "BAHAMAS", new Vector2(24.3f, -76.0f) }, { "BAHRAIN", new Vector2(26.07f, 50.55f) },
        { "BANGLADESH", new Vector2(23.7f, 90.3f) }, { "BARBADOS", new Vector2(13.19f, -59.54f) },
        { "BELARUS", new Vector2(53.7f, 28.0f) }, { "BELGIUM", new Vector2(50.6f, 4.6f) },
        { "BELIZE", new Vector2(17.2f, -88.6f) }, { "BENIN", new Vector2(9.6f, 2.3f) },
        { "BHUTAN", new Vector2(27.4f, 90.4f) }, { "BOLIVIA", new Vector2(-16.7f, -64.7f) },
        { "BOTSWANA", new Vector2(-22.3f, 24.7f) }, { "BRAZIL", new Vector2(-10.0f, -52.0f) },
        { "BRUNEI", new Vector2(4.5f, 114.7f) }, { "BULGARIA", new Vector2(42.7f, 25.4f) },
        { "BURKINA FASO", new Vector2(12.3f, -1.6f) }, { "BURUNDI", new Vector2(-3.4f, 29.9f) },
        { "CAMBODIA", new Vector2(12.6f, 104.9f) }, { "CAMEROON", new Vector2(5.7f, 12.4f) },
        { "CANADA", new Vector2(56.0f, -106.0f) }, { "CAPE VERDE", new Vector2(15.1f, -23.6f) },
        { "CHAD", new Vector2(15.4f, 18.7f) }, { "CHILE", new Vector2(-30.0f, -70.8f) },
        { "CHINA", new Vector2(35.0f, 103.0f) }, { "COLOMBIA", new Vector2(4.1f, -73.0f) },
        { "COMOROS", new Vector2(-11.9f, 43.9f) }, { "CONGO", new Vector2(-0.8f, 15.2f) },
        { "COSTA RICA", new Vector2(9.9f, -84.1f) }, { "CROATIA", new Vector2(45.4f, 16.0f) },
        { "CUBA", new Vector2(21.8f, -79.0f) }, { "CYPRUS", new Vector2(35.0f, 33.2f) },
        { "CZECH REPUBLIC", new Vector2(49.8f, 15.5f) }, { "DENMARK", new Vector2(56.0f, 9.3f) },
        { "DJIBOUTI", new Vector2(11.8f, 42.6f) }, { "DOMINICA", new Vector2(15.42f, -61.35f) },
        { "DOMINICAN R", new Vector2(18.8f, -70.5f) }, { "ECUADOR", new Vector2(-1.5f, -78.4f) },
        { "EGYPT", new Vector2(26.5f, 29.8f) }, { "EL SALVADOR", new Vector2(13.75f, -88.9f) },
        { "ENGLAND", new Vector2(52.5f, -1.5f) }, { "ESTONIA", new Vector2(58.7f, 25.5f) },
        { "ETHIOPIA", new Vector2(8.6f, 39.6f) }, { "FIJI", new Vector2(-17.8f, 178.0f) },
        { "FINLAND", new Vector2(63.5f, 27.0f) }, { "FRANCE", new Vector2(46.6f, 2.4f) },
        { "GABON", new Vector2(-0.6f, 11.6f) }, { "GAMBIA", new Vector2(13.45f, -15.4f) },
        { "GEORGIA", new Vector2(42.2f, 43.5f) }, { "GERMANY", new Vector2(51.1f, 10.4f) },
        { "GHANA", new Vector2(7.9f, -1.0f) }, { "GREECE", new Vector2(39.3f, 22.0f) },
        { "GRENADA", new Vector2(12.12f, -61.68f) }, { "GUATEMALA", new Vector2(15.6f, -90.3f) },
        { "GUINEA", new Vector2(10.4f, -10.9f) }, { "GUYANA", new Vector2(5.0f, -58.9f) },
        { "HAITI", new Vector2(19.0f, -72.6f) }, { "HONDURAS", new Vector2(14.8f, -86.8f) },
        { "HUNGARY", new Vector2(47.2f, 19.4f) }, { "ICELAND", new Vector2(64.9f, -18.6f) },
        { "INDIA", new Vector2(22.0f, 79.0f) }, { "INDONESIA", new Vector2(-1.0f, 114.0f) },
        { "IRAN", new Vector2(32.5f, 54.0f) }, { "IRAQ", new Vector2(33.0f, 43.7f) },
        { "IRELAND", new Vector2(53.2f, -8.0f) }, { "ISRAEL", new Vector2(31.0f, 34.85f) },
        { "ITALY", new Vector2(42.8f, 12.6f) }, { "JAMAICA", new Vector2(18.1f, -77.3f) },
        { "JAPAN", new Vector2(36.5f, 138.5f) }, { "JORDAN", new Vector2(31.0f, 36.5f) },
        { "KAZAKHSTAN", new Vector2(48.0f, 67.0f) }, { "KENYA", new Vector2(0.2f, 37.9f) },
        { "KUWAIT", new Vector2(29.3f, 47.6f) }, { "KYRGYZSTAN", new Vector2(41.4f, 74.6f) },
        { "LATVIA", new Vector2(56.9f, 24.9f) }, { "LEBANON", new Vector2(33.9f, 35.9f) },
        { "LESOTHO", new Vector2(-29.6f, 28.2f) }, { "LIBERIA", new Vector2(6.4f, -9.4f) },
        { "LIBYA", new Vector2(27.0f, 17.0f) }, { "LIECHTENSTEIN", new Vector2(47.16f, 9.55f) },
        { "LITHUANIA", new Vector2(55.3f, 23.9f) }, { "LUXEMBOURG", new Vector2(49.8f, 6.1f) },
        { "MADAGASCAR", new Vector2(-19.4f, 46.7f) }, { "MALAWI", new Vector2(-13.2f, 34.3f) },
        { "MALAYSIA", new Vector2(3.9f, 102.2f) }, { "MALDIVES", new Vector2(3.2f, 73.2f) },
        { "MALI", new Vector2(17.6f, -2.0f) }, { "MALTA", new Vector2(35.9f, 14.4f) },
        { "MAURITIUS", new Vector2(-20.3f, 57.6f) }, { "MEXICO", new Vector2(23.6f, -102.5f) },
        { "MOLDOVA", new Vector2(47.2f, 28.5f) }, { "MONACO", new Vector2(43.74f, 7.42f) },
        { "MONGOLIA", new Vector2(46.9f, 103.8f) }, { "MONTENEGRO", new Vector2(42.8f, 19.3f) },
        { "MOROCCO", new Vector2(31.8f, -7.1f) }, { "MOZAMBIQUE", new Vector2(-18.7f, 35.5f) },
        { "MYANMAR", new Vector2(21.9f, 95.9f) }, { "NAMIBIA", new Vector2(-22.6f, 17.1f) },
        { "NEPAL", new Vector2(28.4f, 84.1f) }, { "NETHERLANDS", new Vector2(52.2f, 5.6f) },
        { "NEW ZEALAND", new Vector2(-38.5f, 176.0f) }, { "NICARAGUA", new Vector2(12.9f, -85.2f) },
        { "NIGER", new Vector2(17.6f, 8.1f) }, { "NIGERIA", new Vector2(9.1f, 8.7f) },
        { "NORWAY", new Vector2(61.5f, 9.0f) }, { "OMAN", new Vector2(20.5f, 56.5f) },
        { "PAKISTAN", new Vector2(30.0f, 69.3f) }, { "PANAMA", new Vector2(8.5f, -80.1f) },
        { "PAPUA GUINEA", new Vector2(-6.3f, 144.0f) }, { "PARAGUAY", new Vector2(-23.4f, -58.4f) },
        { "PERU", new Vector2(-9.2f, -75.0f) }, { "PHILIPPINES", new Vector2(15.5f, 121.0f) },
        { "POLAND", new Vector2(52.1f, 19.4f) }, { "PORTUGAL", new Vector2(39.6f, -8.0f) },
        { "QATAR", new Vector2(25.3f, 51.2f) }, { "ROMANIA", new Vector2(45.9f, 24.97f) },
        { "RUSSIA", new Vector2(62.0f, 95.0f) }, { "RWANDA", new Vector2(-1.94f, 29.87f) },
        { "SAUDI ARABIA", new Vector2(24.0f, 45.0f) }, { "SERBIA", new Vector2(44.0f, 20.9f) },
        { "SEYCHELLES", new Vector2(-4.68f, 55.49f) }, { "SINGAPORE", new Vector2(1.35f, 103.82f) },
        { "SLOVAKIA", new Vector2(48.7f, 19.7f) }, { "SLOVENIA", new Vector2(46.15f, 14.99f) },
        { "SOMALIA", new Vector2(4.0f, 46.5f) }, { "SOUTH AFRICA", new Vector2(-30.6f, 24.0f) },
        { "SOUTH KOREA", new Vector2(36.4f, 127.9f) }, { "SPAIN", new Vector2(40.2f, -3.7f) },
        { "SRI LANKA", new Vector2(7.87f, 80.77f) }, { "SUDAN", new Vector2(15.5f, 30.2f) },
        { "SURINAME", new Vector2(4.0f, -56.0f) }, { "SWEDEN", new Vector2(62.5f, 15.0f) },
        { "SWITZERLAND", new Vector2(46.8f, 8.2f) }, { "SYRIA", new Vector2(35.0f, 38.5f) },
        { "TAIWAN", new Vector2(23.7f, 121.0f) }, { "TAJIKISTAN", new Vector2(38.9f, 71.3f) },
        { "TANZANIA", new Vector2(-6.4f, 34.9f) }, { "THAILAND", new Vector2(15.9f, 101.0f) },
        { "TUNISIA", new Vector2(34.0f, 9.5f) }, { "TURKEY", new Vector2(39.0f, 35.2f) },
        { "TURKMENISTAN", new Vector2(39.0f, 59.6f) }, { "UGANDA", new Vector2(1.4f, 32.3f) },
        { "UKRAINE", new Vector2(49.0f, 31.2f) }, { "UAE", new Vector2(23.9f, 54.0f) },
        { "UNITED KINGDOM", new Vector2(54.5f, -2.5f) }, { "UNITED STATES", new Vector2(39.0f, -98.0f) },
        { "URUGUAY", new Vector2(-32.8f, -56.0f) }, { "UZBEKISTAN", new Vector2(41.4f, 64.6f) },
        { "VENEZUELA", new Vector2(7.1f, -66.2f) }, { "VIETNAM", new Vector2(13.5f, 108.2f) },
        { "YEMEN", new Vector2(15.6f, 48.0f) }, { "ZAMBIA", new Vector2(-13.1f, 27.8f) },
        { "ZIMBABWE", new Vector2(-19.0f, 29.2f) },
    };

    // =========================================================
    // RUNTIME
    // =========================================================

    private RectTransform _markerRoot;
    private RectTransform _pulseRect;
    private Image _pulseImage;
    private TextMeshProUGUI _label;
    private float _shownAt = -1f;
    private bool _visible;

    private static Sprite _ringSprite;
    private static Sprite _discSprite;

    public bool IsShowing => _visible;

    public void SetLabelFont(TMP_FontAsset font)
    {
        if (font == null) return;
        if (labelFont == null) labelFont = font;
        if (_label != null) _label.font = labelFont;
    }

    /// <summary>Show the marker on the given country (name as listed in CountrySelector).</summary>
    public void Highlight(string countryName, string code)
    {
        if (string.IsNullOrEmpty(countryName)) { Hide(); return; }

        string key = countryName.Trim().ToUpperInvariant();
        if (!CountryLatLon.TryGetValue(key, out Vector2 latLon))
        {
            Debug.LogWarning("[CountryMapHighlighter] No map position for: " + key);
            Hide();
            return;
        }

        if (!EnsureMarker()) return;

        _markerRoot.anchoredPosition = LatLonToMapLocal(latLon.x, latLon.y);
        _markerRoot.SetAsLastSibling();

        if (_label != null)
        {
            _label.gameObject.SetActive(showLabel);
            _label.text = string.IsNullOrEmpty(code) ? key : key + "  ·  " + code.ToUpperInvariant();
        }

        _markerRoot.gameObject.SetActive(true);
        _markerRoot.localScale = Vector3.zero;
        _shownAt = Time.unscaledTime;
        _visible = true;
    }

    public void Hide()
    {
        _visible = false;
        if (_markerRoot != null) _markerRoot.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!_visible || _markerRoot == null) return;

        float t = Time.unscaledTime - _shownAt;

        // Pop-in with a little overshoot
        float p = popDuration > 0f ? Mathf.Clamp01(t / popDuration) : 1f;
        const float back = 1.70158f;
        float q = p - 1f;
        float eased = 1f + (back + 1f) * q * q * q + back * q * q; // ease-out-back
        _markerRoot.localScale = Vector3.one * eased;

        // Expanding, fading pulse ring
        if (_pulseRect != null && _pulseImage != null && pulseDuration > 0f)
        {
            float k = (t % pulseDuration) / pulseDuration;
            _pulseRect.localScale = Vector3.one * Mathf.Lerp(1f, pulseMaxScale, k);
            Color c = ringColor;
            c.a = ringColor.a * (1f - k);
            _pulseImage.color = c;
        }
    }

    // =========================================================
    // POSITIONING
    // =========================================================

    private Vector2 LatLonToMapLocal(float lat, float lon)
    {
        float u = U0 + U1 * lon;
        float yPx = Y0 + Y1 * lat + Y2 * lat * lat + Y3 * lat * lat * lat;
        float v = 1f - yPx / MapPixelHeight;

        // The Image preserves aspect, so the picture may not fill the whole rect.
        Rect r = mapImage.rectTransform.rect;
        Rect drawn = r;
        Sprite sp = mapImage.sprite;
        if (mapImage.preserveAspect && sp != null && sp.rect.height > 0f && r.height > 0f)
        {
            float spriteAspect = sp.rect.width / sp.rect.height;
            float rectAspect = r.width / r.height;
            if (rectAspect > spriteAspect)
            {
                float w = r.height * spriteAspect;
                drawn = new Rect(r.center.x - w * 0.5f, r.yMin, w, r.height);
            }
            else
            {
                float h = r.width / spriteAspect;
                drawn = new Rect(r.xMin, r.center.y - h * 0.5f, r.width, h);
            }
        }

        // Marker anchors sit at the rect's centre, so return an offset from the centre.
        Vector2 local = new Vector2(drawn.xMin + u * drawn.width, drawn.yMin + v * drawn.height);
        return local - r.center;
    }

    // =========================================================
    // MARKER CREATION
    // =========================================================

    private bool EnsureMarker()
    {
        if (_markerRoot != null) return true;

        if (mapImage == null) mapImage = FindMapImage();
        if (mapImage == null)
        {
            Debug.LogWarning("[CountryMapHighlighter] World map Image not found; cannot show marker.");
            return false;
        }

        EnsureSprites();

        _markerRoot = NewRect("CountryHighlightMarker", mapImage.transform, markerDiameter);

        NewImage("Glow", _markerRoot, markerDiameter * 1.9f, _discSprite, glowColor);
        var pulse = NewImage("Pulse", _markerRoot, markerDiameter, _ringSprite, ringColor);
        _pulseRect = pulse.rectTransform;
        _pulseImage = pulse;
        NewImage("Ring", _markerRoot, markerDiameter, _ringSprite, ringColor);
        NewImage("Dot", _markerRoot, markerDiameter * 0.28f, _discSprite, dotColor);

        var labelRect = NewRect("Label", _markerRoot, markerDiameter);
        labelRect.sizeDelta = new Vector2(markerDiameter * 20f, labelFontSize * 1.6f);
        labelRect.anchoredPosition = new Vector2(0f, markerDiameter * 0.75f + labelFontSize * 0.8f);
        _label = labelRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (labelFont != null) _label.font = labelFont;
        _label.fontSize = labelFontSize;
        _label.fontStyle = FontStyles.Bold;
        _label.color = labelColor;
        _label.alignment = TextAlignmentOptions.Center;
        _label.textWrappingMode = TextWrappingModes.NoWrap;
        _label.overflowMode = TextOverflowModes.Overflow;
        _label.raycastTarget = false;

        _markerRoot.gameObject.SetActive(false);
        return true;
    }

    private Image FindMapImage()
    {
        var images = FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var img in images)
        {
            if (img != null && img.sprite != null &&
                img.sprite.name.Contains("Registration_Prefixes_Map"))
                return img;
        }
        return null;
    }

    private static RectTransform NewRect(string name, Transform parent, float size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = Vector2.zero;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
        return rt;
    }

    private static Image NewImage(string name, Transform parent, float size, Sprite sprite, Color color)
    {
        var rt = NewRect(name, parent, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Procedural sprites so the marker needs no new art assets.
    private static void EnsureSprites()
    {
        if (_ringSprite == null) _ringSprite = MakeCircleSprite(128, 0.78f, 0.06f, "CountryMarkerRing");
        if (_discSprite == null) _discSprite = MakeCircleSprite(128, 0f, 0.5f, "CountryMarkerDisc");
    }

    /// <param name="inner">Inner radius (0..1 of outer). 0 = filled disc.</param>
    /// <param name="soft">Edge softness (0..1 of radius).</param>
    private static Sprite MakeCircleSprite(int size, float inner, float soft, string name)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float c = (size - 1) * 0.5f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c; // 0 centre .. 1 edge
                float outerA = Mathf.Clamp01((1f - d) / Mathf.Max(0.001f, soft));
                float innerA = inner > 0f ? Mathf.Clamp01((d - inner) / Mathf.Max(0.001f, soft)) : 1f;
                byte a = (byte)(255f * outerA * innerA);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = name;
        return sprite;
    }
}
