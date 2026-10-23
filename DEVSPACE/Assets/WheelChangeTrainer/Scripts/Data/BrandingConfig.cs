using UnityEngine;

namespace WheelChangeTrainer
{
    /// <summary>One asset per client. Swap it to white-label the whole app (UI colours, names, logo, backend).</summary>
    [CreateAssetMenu(menuName = "Wheel Change Trainer/Branding Config", fileName = "Branding")]
    public class BrandingConfig : ScriptableObject
    {
        [Header("Identity")]
        public string companyName = "Your Company";
        public string productName = "XR Service Trainer";
        public Sprite logo;

        [Header("Colours")]
        public Color primaryColor = new Color(0.11f, 0.47f, 0.95f);
        public Color accentColor = new Color(1f, 0.74f, 0.1f);
        public Color successColor = new Color(0.2f, 0.8f, 0.4f);
        public Color errorColor = new Color(0.95f, 0.27f, 0.27f);
        public Color panelColor = new Color(0.07f, 0.08f, 0.1f, 0.92f);
        public Color textColor = Color.white;

        [Header("Backend (optional)")]
        [Tooltip("Base URL. Events POST to {endpoint}/events, results to {endpoint}/sessions.")]
        public string telemetryEndpoint;
        public string apiKey;
        public string organisationId;
    }
}
