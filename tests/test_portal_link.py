import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


class PortalLinkTests(unittest.TestCase):
    def test_portal_link_normalizes_codes_and_rejects_invalid_input(self):
        with tempfile.TemporaryDirectory() as temp:
            exe = Path(temp) / "PortalLinkHarness.exe"
            source = ROOT / "ScuolaOnLine" / "PortalLink.cs"
            harness = ROOT / "tests" / "portal_link_harness.cs"
            compiler = Path(r"C:\Program Files (x86)\MSBuild\14.0\Bin\csc.exe")
            build = subprocess.run(
                [str(compiler), "/nologo", "/out:" + str(exe), str(source), str(harness)],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(0, build.returncode, build.stdout + build.stderr)
            run = subprocess.run([str(exe)], capture_output=True, text=True, check=False)
            self.assertEqual(0, run.returncode, run.stdout + run.stderr)
            self.assertIn("2 valid cases and 5 invalid cases passed", run.stdout)


if __name__ == "__main__":
    unittest.main()
