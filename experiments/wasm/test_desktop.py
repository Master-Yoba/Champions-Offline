"""Check the installed-app smoke policy without requiring a Mac."""
from pathlib import Path
import subprocess
import tempfile
import unittest
from unittest.mock import patch

import desktop


class DesktopSmoke(unittest.TestCase):
    def exercise(self, outcomes, arch='x86_64', system='Darwin'):
        def launch(args, cwd, timeout):
            self.assertEqual(timeout, 660 if system == 'Darwin' and arch == 'x86_64' else 360)
            path = cwd / 'desktop-smoke.txt'
            self.assertFalse(path.exists())
            code, report = outcomes.pop(0)
            if report:
                path.write_text(report)
            return subprocess.CompletedProcess(args, code)

        with tempfile.TemporaryDirectory() as work, patch.object(desktop, 'SYSTEM', system), \
                patch('platform.machine', return_value=arch), patch('subprocess.run', launch), \
                patch('builtins.print'):
            desktop.smoke('board', Path(work))

    def test_cold_start(self):
        for stage in ('starting', 'Blazor%20render'):
            self.exercise([(1, 'timeout%3A%20initial%20' + stage), (0, 'passed')])

    def test_only_one_retry(self):
        with self.assertRaises(subprocess.CalledProcessError):
            self.exercise([(1, 'timeout: initial starting')] * 2)

    def test_fail_immediately(self):
        for outcome in [(1, 'timeout: reload Blazor render'), (1, 'timeout: initial create game'),
                        (1, 'restore: mismatch'), (1, None), (-9, 'timeout: initial starting')]:
            with self.assertRaises(subprocess.CalledProcessError):
                self.exercise([outcome])
        for arch, system in [('arm64', 'Darwin'), ('x86_64', 'Linux')]:
            with self.assertRaises(subprocess.CalledProcessError):
                self.exercise([(1, 'timeout: initial starting')], arch, system)

    def test_requires_report(self):
        with self.assertRaises(SystemExit):
            self.exercise([(0, None)])


if __name__ == '__main__':
    unittest.main()
