using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.Common
{
    public class Helper
    {
        static public string GetHoursMinsString(int Minutes)
        {
            string result = string.Empty;

            if (Minutes < 0)
                result = "-";

            Minutes = System.Math.Abs(Minutes);

            string formatHoursMins = String.Format("{0:N0}", (Minutes / 60)) + ":" + String.Format("{00:00}", (Minutes % 60));

            return result += formatHoursMins;
        }
    }
}
