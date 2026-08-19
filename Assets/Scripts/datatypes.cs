using System;
using UnityEngine;

namespace MetaQuestWindowRetrofit
{
    /// <summary>
    /// Stores the active window parameters captured during the session.
    /// </summary>
    [Serializable]
    public class WindowData
    {
        public float widthInInches = 35.25f;
        public float heightInInches = 59.25f;
        public float uValue = 0.48f; // Standard default window IECC max value
        public string locationZip = "78666"; // Default: San Marcos, TX
        public string locationCity = "San Marcos, TX";
        public string season = "Summer"; // Default season
    }

    /// <summary>
    /// Stores output financial reports for a window option.
    /// </summary>
    [Serializable]
    public class EnergyCostReport
    {
        public float costPerHour;
        public float costPerDay;
        public float costPerMonth;
    }

    /// <summary>
    /// Data model for retrofit options (Windows, Blinds, Curtains).
    /// </summary>
    [Serializable]
    public class RetrofitOption
    {
        public string title;
        public string dimensions;
        public float uValue;
        public Sprite optionImage;
    }
}