using System;
using ScuolaOnLine;

class PortalLinkHarness
{
    static int Main()
    {
        if (PortalLink.CreateUri("SOL_0125").AbsoluteUri != "https://scuolaonline.soluzione-web.it/SOL_0125/") return 1;
        if (PortalLink.CreateUri(" 0125 ").AbsoluteUri != "https://scuolaonline.soluzione-web.it/SOL_0125/") return 2;
        string[] invalid = { "", "SOL_", "../admin", "0125?x=1", "AB12" };
        foreach (string value in invalid)
        {
            try { PortalLink.CreateUri(value); return 3; }
            catch (ArgumentException) { }
        }
        Console.WriteLine("PortalLink: 2 valid cases and 5 invalid cases passed.");
        return 0;
    }
}
