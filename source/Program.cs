using System;
using DriverInfo.UI;
using WUH.Shared;

namespace DriverInfo
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args) => UtilityForm.RunApp("Driver Information", () => new MainForm());
    }
}
