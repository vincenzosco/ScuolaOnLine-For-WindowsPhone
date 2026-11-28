import subprocess
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CSC = Path(r"C:\Program Files (x86)\MSBuild\14.0\Bin\csc.exe")


class TileTests(unittest.TestCase):
    def test_homework_and_average_are_computed_for_the_tile(self):
        with tempfile.TemporaryDirectory() as temp:
            exe = Path(temp) / "TileHarness.exe"
            sources = [
                ROOT / "ScuolaOnLine" / "Api" / "Json.cs",
                ROOT / "ScuolaOnLine" / "HtmlText.cs",
                ROOT / "ScuolaOnLine" / "Api" / "TileSnapshot.cs",
                ROOT / "tests" / "tile_harness.cs",
            ]
            build = subprocess.run(
                [str(CSC), "/nologo", "/out:" + str(exe)] + [str(path) for path in sources],
                capture_output=True,
                text=True,
                check=False,
            )
            self.assertEqual(0, build.returncode, build.stdout + build.stderr)

            run = subprocess.run([str(exe)], capture_output=True, text=True, check=False)
            self.assertEqual(0, run.returncode, run.stdout + run.stderr)
            self.assertIn("tutte le verifiche superate", run.stdout)


if __name__ == "__main__":
    unittest.main()
