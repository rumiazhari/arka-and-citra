# Paired scene counters

The first value in each pair comes from the base with the camera harness. The second comes from the revised environment. The object, draw and primitive columns use Godot rendering counters collected before readback. Mean JPEG luma uses Pillow's 8-bit L conversion for the whole frame. It is sensitive to how much sky, masonry and shadow the camera sees. It does not measure scene illuminance.

('OpenGL API 4.5 (Core Profile) Mesa 25.0.7-2+deb13u1 - Compatibility - Using Device: Mesa - llvmpipe (LLVM 19.1.7, 256 bits)', 'P05 tier=Low', (480, 270), 'P10 altitude=53 azimuth=34 cloud=0.42 energy=1.36')

View | Objects | Draw calls | Submitted primitives | JPEG luma
---|---:|---:|---:|---:
passage-iso | 5,234 → 5,350 | 6,099 → 6,225 | 12,428,752 → 12,499,210 | 116.91 → 113.12
passage-eye | 8,808 → 8,920 | 10,072 → 10,201 | 15,081,024 → 15,138,458 | 114.57 → 92.13
kost-iso | 4,658 → 4,775 | 5,355 → 5,478 | 7,058,351 → 7,117,156 | 93.76 → 91.53
kost-eye | 5,143 → 5,229 | 5,429 → 5,516 | 5,927,305 → 5,960,497 | 42.20 → 37.61
gang-iso | 5,302 → 5,469 | 6,458 → 6,638 | 8,732,149 → 8,827,601 | 90.08 → 84.21
gang-eye | 8,744 → 8,872 | 10,067 → 10,209 | 13,782,283 → 13,845,759 | 64.92 → 62.43
warung-iso | 3,165 → 3,235 | 3,729 → 3,803 | 7,786,644 → 7,843,668 | 76.51 → 74.54
warung-eye | 5,472 → 5,544 | 6,342 → 6,422 | 9,015,696 → 9,058,838 | 64.17 → 62.45
home-iso | 3,577 → 3,659 | 4,090 → 4,174 | 8,092,801 → 8,137,604 | 66.65 → 60.27
home-eye | 7,251 → 7,361 | 8,735 → 8,857 | 12,455,835 → 12,516,411 | 43.90 → 43.31
roofs-iso | 12,077 → 12,346 | 14,337 → 14,629 | 11,206,719 → 11,328,499 | 110.57 → 106.62
roofs-eye | 12,567 → 12,853 | 14,269 → 14,575 | 9,721,936 → 9,856,994 | 131.42 → 131.00
wires-iso | 3,944 → 4,043 | 4,541 → 4,651 | 6,493,449 → 6,559,751 | 102.15 → 96.51
wires-eye | 3,279 → 3,326 | 3,623 → 3,672 | 4,403,464 → 4,428,561 | 115.93 → 70.38
Median | 5,268.0 → 5,409.5 | 6,220.5 → 6,323.5 | 8,873,922.5 → 8,943,219.5 | 91.92 → 79.37

## Preset samples

```text
day-0 P10 altitude=53 azimuth=34 cloud=0.42 energy=1.36 eye luma 43.33
day-7 P10 altitude=53 azimuth=34 cloud=0.42 energy=1.36 eye luma 43.59
day-30 P10 altitude=53 azimuth=34 cloud=0.42 energy=1.36 eye luma 42.19
day-90 P10 altitude=53 azimuth=34 cloud=0.42 energy=1.36 eye luma 43.01
day-365 P10 altitude=53 azimuth=34 cloud=0.42 energy=1.36 eye luma 40.52
rain P10 altitude=53 azimuth=34 cloud=0.9 energy=0.5871263 eye luma 64.5
sunset P10 altitude=4 azimuth=-86 cloud=0.42 energy=0.19992259 eye luma 21.71
blackout P10 altitude=-24 azimuth=-110 cloud=0.42 energy=0 eye luma 12.42
harvest P10 altitude=53 azimuth=34 cloud=0.42 energy=1.36 eye luma 89.88
```
