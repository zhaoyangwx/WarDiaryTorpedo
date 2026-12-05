/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Font
 *  javax.microedition.lcdui.Graphics
 */
import javax.microedition.lcdui.Font;
import javax.microedition.lcdui.Graphics;

public final class d
extends o {
    private final int var_int_d = f.var_int_a;
    private final int var_int_e = f.var_int_b;
    private c[] var_c_arr_a;
    private o var_o_a = null;
    private boolean var_boolean_d = false;
    public int var_int_a;
    public int var_int_b;
    private int f;
    private int g;
    private int h = 0;
    private int i;
    public int var_int_c = 0;
    private boolean var_boolean_e = false;
    public boolean var_boolean_a = true;
    public boolean var_boolean_b = false;
    public boolean var_boolean_c = false;
    private byte[] var_byte_arr_a;
    private byte var_byte_a = (byte)-1;
    private static short[][] var_short_arr_arr_a;

    public d(c[] cArray, int n2, o o2, String string) {
        this.var_o_a = o2;
        this.var_c_arr_a = cArray;
        this.var_int_a = n2;
        this.g = n2;
        this.a();
        if (string != null) {
            this.a(string, 0);
            this.var_boolean_e = true;
        }
    }

    public final void a() {
        int n2;
        Font font;
        int n3;
        int n4;
        int n5 = 0;
        for (n4 = 0; n4 < this.var_c_arr_a.length; ++n4) {
            if (n5 >= this.var_c_arr_a[n4].d) continue;
            n5 = this.var_c_arr_a[n4].d;
        }
        n4 = 0;
        for (n3 = 0; n3 < this.var_c_arr_a.length; ++n3) {
            n4 += this.var_c_arr_a[n3].e + 2;
        }
        n4 -= 2;
        if (this.var_byte_a >= 0) {
            n4 += b.a(851, 3);
            n4 += b.a(860, 3);
        }
        if (this.var_int_a + 4 > 208 - (n3 = (font = Font.getFont((int)32, (int)0, (int)0)).getHeight() + 4) * 2) {
            this.var_int_a = 208 - n3 * 2 - 4;
        }
        this.var_int_b = n5;
        this.f = 0;
        this.g = this.var_int_a;
        int n6 = this.var_int_d != -1 ? b.a(this.var_int_d, 3) + 2 : 0;
        int n7 = n2 = this.var_int_e != -1 ? b.a(this.var_int_e, 3) + 2 : 0;
        if (n4 > this.g) {
            this.f += n6;
            this.g -= n6 + n2;
            this.i = n4 - this.g;
            return;
        }
        this.i = 0;
    }

    public final void b() {
        if (this.h + 20 > this.i) {
            this.h = this.i;
            return;
        }
        this.h += 20;
    }

    public final void c() {
        if (this.h - 20 < 0) {
            this.h = 0;
            return;
        }
        this.h -= 20;
    }

    public final void void_c(int n2) {
        switch (n2) {
            case 1: {
                this.c();
                break;
            }
            case 2: {
                this.b();
                break;
            }
            case 5: 
            case 7: 
            case 15: {
                if (a.var_boolean_k) {
                    a.a(true);
                }
                if (this.var_boolean_b || n2 == 6 && !this.var_boolean_e) break;
                a.R();
                if (this.var_o_a == null) break;
                this.h = 0;
                j.a(this.var_o_a);
                break;
            }
            case 6: {
                if (a.var_boolean_k) {
                    a.a(false);
                }
                a.R();
                if (this.var_o_a == null) break;
                this.h = 0;
                j.a(this.var_o_a);
            }
        }
        if (this.var_boolean_b) {
            this.var_o_a.void_c(n2);
            this.var_o_a.void_e(0);
            this.var_o_a.void_e(0);
        }
    }

    public final void T() {
        if (this.var_o_a != null) {
            this.var_boolean_d = false;
        }
    }

    public final void a(Graphics graphics, int n2, int n3) {
        int n4;
        int n5;
        graphics.setClip(n2, n3, this.var_int_b, this.var_int_a);
        if (this.i > 0) {
            if (this.var_int_d != -1 && this.h > 0) {
                n5 = n2 + (this.var_int_b >> 1) + b.a(this.var_int_d, 4) - (b.a(this.var_int_d, 2) >> 1);
                n4 = n3 + b.a(this.var_int_d, 5);
                b.a(n5, n4, this.var_int_d, graphics);
            }
            if (this.var_int_e != -1 && this.h < this.i) {
                n5 = n2 + (this.var_int_b >> 1) + b.a(this.var_int_e, 4) - (b.a(this.var_int_e, 2) >> 1);
                n4 = n3 + this.var_int_a - b.a(this.var_int_e, 5) - b.a(this.var_int_e, 3);
                b.a(n5, n4, this.var_int_e, graphics);
            }
        }
        graphics.setClip(n2, n3 + this.f, this.var_int_b, this.g);
        n5 = n3 + this.f;
        for (int i2 = 0; i2 < this.var_c_arr_a.length; ++i2) {
            int n6;
            if (this.var_byte_arr_a != null && i2 == 0) {
                n4 = n2 + (this.var_int_b >> 1);
                b.a(n4, n5 - this.h, 860 + this.var_byte_a, graphics);
                n5 += b.a(860, 3);
            }
            n4 = (this.var_c_arr_a[i2].var_int_a & 2) != 0 ? n2 + (this.var_int_b - this.var_c_arr_a[i2].d >> 1) : n2;
            this.var_c_arr_a[i2].a(graphics, n4, n5 - this.h);
            n5 += this.var_c_arr_a[i2].e + 2;
            if (this.var_byte_arr_a == null || i2 != 0) continue;
            int n7 = 0;
            for (n6 = 0; n6 < this.var_byte_arr_a.length; ++n6) {
                if (this.var_byte_arr_a[n6] <= 0) continue;
                ++n7;
            }
            if (n7 == 0) continue;
            n6 = b.a(853, 2) + 3;
            n4 = n2 + (this.var_int_b - n6 * (n7 - 1) + 1 >> 1);
            for (int i3 = 0; i3 < this.var_byte_arr_a.length; ++i3) {
                if (this.var_byte_arr_a[i3] < 1) continue;
                d.a(n4, n5 - this.h, 0 + i3 * 3 + this.var_byte_arr_a[i3] - 1, graphics);
                n4 += n6;
            }
        }
    }

    public final void c(Graphics graphics) {
        if (this.var_boolean_c) {
            this.var_o_a.c(graphics);
        }
        if (this.var_o_a != null && !this.var_boolean_d) {
            this.var_o_a.c(graphics);
            this.var_boolean_d = true;
        }
        int n2 = this.var_int_b + 4;
        int n3 = this.var_int_a + 8;
        int n4 = a.var_short_a + (176 - this.var_int_b >> 1) - 2;
        int n5 = a.var_short_b + (208 - this.var_int_a >> 1) - 2;
        graphics.setClip(n4, n5, n2, n3);
        if (this.var_boolean_a) {
            graphics.setColor(0);
            graphics.fillRect(n4, n5, n2, n3);
            graphics.setColor(0x898988);
            graphics.drawRect(n4, n5, n2 - 1, n3 - 1);
        }
        graphics.setColor(0xFFFFFF);
        this.a(graphics, n4 + 2, n5 + 2);
    }

    public final void a(byte[] byArray, byte by) {
        this.var_byte_arr_a = byArray;
        this.var_byte_a = by;
        this.g += b.a(851, 3);
        if (this.var_int_c > this.g) {
            this.i = this.var_int_c - this.g;
            return;
        }
        this.i = 0;
    }

    public static final void a(int n2, int n3, int n4, Graphics graphics) {
        for (int i2 = 0; i2 < var_short_arr_arr_a[n4].length; i2 += 3) {
            b.a(n2 + var_short_arr_arr_a[n4][i2], n3 + var_short_arr_arr_a[n4][i2 + 1], var_short_arr_arr_a[n4][i2 + 2], graphics);
        }
    }

    static {
        var_short_arr_arr_a = new short[][]{{-7, 0, 851}, {-7, 0, 851, -4, 1, 859}, {-7, 0, 851, -4, 3, 859, -4, 1, 859}, {-7, 0, 853}, {-7, 0, 853, -4, 1, 859}, {-7, 0, 853, -4, 3, 859, -4, 1, 859}, {-7, 0, 854}, {-7, 0, 854, -4, 1, 859}, {-7, 0, 854, -4, 3, 859, -4, 1, 859}, {-7, 0, 855}, {-7, 0, 855, -5, 1, 859}, {-7, 0, 855, -5, 3, 859, -5, 1, 859}, {-6, 0, 852}};
    }
}

