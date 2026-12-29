// Ink contour: the back faces grown by about two pixels, uneven like a pen.
float lebar_tinta(vec3 v,float layar_y,mat4 proj){
    float px=(proj[3][3]>.5?1.:max(.05,-v.z))*2./(abs(proj[1][1])*layar_y);
    return clamp(px*1.7*(layar_y/900.),.0006,.011);
}
