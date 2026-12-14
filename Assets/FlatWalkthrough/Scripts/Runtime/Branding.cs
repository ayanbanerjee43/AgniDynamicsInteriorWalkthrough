using UnityEngine;

namespace FlatWalkthrough
{
    /// <summary>Studio and author details shown in the app (logo, footer, credits, end card).
    /// Edit these strings to change them everywhere.</summary>
    public static class Branding
    {
        public const string Company = "Agni Dynamics";
        public const string Handle = "@agnidynamicspvt";
        public const string Copyright = "© 2026 @agnidynamicspvt. All rights reserved.";

        // ---- author (shown in Credits) ----
        public const string AuthorName = "Ayan Banerjee";
        public const string AuthorRole = "Technical Team Lead · Unity Developer";
        public const string PortfolioUrl = "https://ayanbanerjee43.github.io/portfolio/";
        public const string LinkedInUrl = "https://www.linkedin.com/in/ayan-banerjee-b71508164";

        static Texture2D logo;
        public static Texture2D Logo
        {
            get
            {
                if (logo == null) logo = Resources.Load<Texture2D>("FlatWalkthrough/Branding/logo");
                return logo;
            }
        }
    }
}
