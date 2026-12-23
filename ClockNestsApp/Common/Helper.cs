using ClockNestsApp.MVVM.Models.Enums;
using Microsoft.Maui.Storage;
using System;
using System.Globalization;

namespace ClockNestsApp.Common
{
    public static class Helper
    {
        public static string GetHoursMinsString(int minutes)
        {
            string sign = minutes < 0 ? "-" : "";

            long totalMinutes = Math.Abs((long)minutes);

            int hours = (int)(totalMinutes / 60);
            int mins = (int)(totalMinutes % 60);

            return $"{sign}{hours:N0}:{mins:00}";
        }

        public static string GetRegionFormat(this DateTime date)
        {
            int region = Preferences.Get("clocknestregion", -1);

            string format = "dd/MM/yyyy";

            if (region == (int)RegionType.UnitedStatesOfAmerica)
            {
                format = "MM/dd/yyyy";
            }
            else if (region == (int)RegionType.India || region == (int)RegionType.UnitedKingdom)
            {
                format = "dd/MM/yyyy";
            }

            return date.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}