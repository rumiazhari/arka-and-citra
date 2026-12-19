"""Actual readback comparison, not shader timing. Keep measured output and camera controls."""
import json
from pathlib import Path
import sys
import numpy as np
from PIL import Image

def score(ref,other):
    diff=np.max(np.abs(ref-other),axis=2)
    return {'max_channel_mean':round(float(diff.mean()),4),
            'max_channel_p95':round(float(np.percentile(diff,95)),3),
            'fraction_over_2':round(float(np.mean(diff>2)),6)}

def main(d):
    data={}
    for tier in ("low","high"):
        for camera in ("bata","aspal","seng"):
            def pixels(mode):
                im=Image.open(d/f"relief-{tier}-{camera}-{mode}.png").convert('RGB')
                a=np.asarray(im,dtype=np.int16)
                if a.std()<8 or min(a.shape[:2])<128:raise ValueError('blank/incomplete view')
                return a
            base,repeat,measured,normal=(pixels(m) for m in ('sumber','ulang','terukur','normal'))
            aa=score(base,repeat);ab=score(base,measured);flat=score(base,normal)
            # This diagnostic deliberately doesn't equate less image change with
            # performance or a verified perceptual threshold. It records whether the
            # all-normal control is distinguishable from its independent A/A noise.
            tag='visible-source-relief' if flat['max_channel_mean']>aa['max_channel_mean']+.04 else 'below-control-noise'
            data[f'{tier}/{camera}']={'repeat':aa,'measured':ab,'normal_only':flat,'control':tag}
    (d/'perbandingan.json').write_text(json.dumps(data,indent=2)+'\n')
    for k,v in data.items():print('KAV2_RELIEF_AB',k,v)
if __name__=='__main__':main(Path(sys.argv[1]))
