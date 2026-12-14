"""Check a Godot --river-review sweep in a capture directory or the QA archive."""
from pathlib import Path
import argparse
import re
from statistics import median

DEFAULT = Path(__file__).resolve().parents[1]/'docs/qa/riverbank'
SITES = 'bend ridge crossing stairs terrace landing switchback threshold service skyline'.split()


def check(folder):
    source = folder/'capture.txt'
    text = (source if source.exists() else folder/'log').read_text(encoding='utf-8-sig')
    if 'ERROR:' in text or 'Using Device' not in text:
        raise ValueError('Missing device identity or failed render')
    expected = {f'world-{site}-{mode}.jpg' for site in SITES for mode in ('iso', 'eye')}
    pairs = {}
    pattern = r'^RIVER (\w+) eye=(True|False) ms=([\d.]+) draws=(\d+) rss_mib=([\d.]+)$'
    for site, eye, ms, draws, rss in re.findall(pattern, text, re.M):
        mode = 'eye' if eye=='True' else 'iso'
        key = f'world-{site}-{mode}.jpg'
        if key in pairs or text.count(f'WORLD_CAPTURE {key}')!=1:
            raise ValueError(f'Duplicate or unreported capture {key}')
        data = (folder/key).read_bytes()
        if not data.startswith(b'\xff\xd8') or not data.endswith(b'\xff\xd9'):
            raise ValueError(f'Invalid JPEG {key}')
        pairs[key] = float(ms), int(draws), float(rss)
        if min(pairs[key])<=0:
            raise ValueError(f'Invalid sample {key}')
    if expected != pairs.keys():
        raise ValueError(f'Unexpected or missing views {expected ^ pairs.keys()}')
    print(next(line for line in text.splitlines() if 'Using Device' in line))
    for mode in ('iso','eye'):
        rows = [pairs[f'world-{site}-{mode}.jpg'] for site in SITES]
        for name, values in zip(('wall ms','draws','RSS MiB'),zip(*rows)):
            print(f'{mode} {name} min {min(values)} median {median(values):.2f} max {max(values)}')


if __name__=='__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('folder',type=Path,nargs='?',default=DEFAULT)
    check(cli.parse_args().folder)
