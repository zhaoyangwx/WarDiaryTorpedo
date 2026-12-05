/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Font
 *  javax.microedition.lcdui.Graphics
 */
import java.io.DataInputStream;
import java.io.IOException;
import java.util.Vector;
import javax.microedition.lcdui.Font;
import javax.microedition.lcdui.Graphics;

public final class f
extends o {
    public static int var_int_a;
    public static int var_int_b;
    private static m var_m_a;
    private static int[] var_int_arr_a;
    private static int[] var_int_arr_b;
    private int g = -1;
    private String var_java_lang_String_a;
    private int h;
    private int i;
    private int j = 0;
    private int k = 0;
    private int l = 1;
    private Font var_javax_microedition_lcdui_Font_a = Font.getFont((int)64, (int)1, (int)0);
    private int[] var_int_arr_c = new int[2];
    private int[] var_int_arr_d = new int[2];
    private String[] var_java_lang_String_arr_b = new String[2];
    private boolean[] var_boolean_arr_a = new boolean[2];
    private Vector var_java_util_Vector_a = new Vector();
    public int var_int_c = -1;
    private int m = 0;
    private int n = -1;
    private int o;
    public int var_int_d;
    private boolean var_boolean_a = false;
    public int e;
    private boolean var_boolean_b = false;
    private int p;
    private int q;
    private int r;
    private int s;
    public int f;

    public static final void a() {
        var_int_arr_a = new int[17];
        var_int_arr_b = new int[17];
    }

    public f(String string, int n2) {
        this.b(string, n2);
        this.g(2);
    }

    private final void b() {
        this.e = -1;
        if (this.e == -1) {
            Font font = Font.getFont((int)32, (int)0, (int)0);
            this.e = font.getHeight() + 4;
        }
        this.var_int_d = -1;
        if (this.var_int_d == -1) {
            this.var_int_d = this.var_javax_microedition_lcdui_Font_a.getHeight() + 4;
            if (this.i != -1) {
                this.var_int_d = Math.max(this.var_int_d, b.a(this.i, 3));
            }
        }
        this.o = 0;
        this.p = 5;
        this.q = 11 + this.o + this.var_int_d;
        this.r = -5;
        if (this.r < 0) {
            this.r = o.af - this.p + this.r;
        }
        this.s = -11;
        if (this.s < 0) {
            this.s = o.ag - this.e - this.q + this.s;
        }
        this.f = this.r - 4;
    }

    public final int a(c[] cArray, int n2, int n3, int n4) {
        h h2 = new h();
        new h().var_c_arr_a = cArray;
        h2.var_byte_a = (byte)n2;
        h2.var_short_a = (short)n3;
        h2.b = (short)n4;
        this.var_java_util_Vector_a.addElement(h2);
        int n5 = this.var_java_util_Vector_a.size() - 1;
        if (this.var_int_c == -1) {
            this.void_b(n5);
        }
        return n5;
    }

    public final int a(c c2) {
        return this.a(new c[]{c2}, 0, -1, -1);
    }

    public final int a(c c2, int n2) {
        return this.a(new c[]{c2}, 1, n2, -1);
    }

    public final void void_a(int n2) {
        if (this.var_int_c == n2) {
            if (this.var_java_util_Vector_a.size() == 1) {
                this.void_b(-1);
            } else {
                this.void_b(this.int_d(this.var_int_c));
                if (this.var_int_c == -1) {
                    this.void_b(this.int_e(this.var_int_c));
                }
            }
        }
        this.var_java_util_Vector_a.removeElementAt(n2);
        if (this.var_int_c != -1) {
            if (this.var_int_c > n2) {
                this.void_b(this.var_int_c - 1);
                return;
            }
            this.f();
        }
    }

    public final void void_b(int n2) {
        if (n2 != -1) {
            if (this.boolean_a(n2)) {
                this.var_int_c = n2;
                if (this.g != -1) {
                    f.var_int_arr_a[this.g] = n2;
                }
                this.g(2);
            }
        } else {
            this.var_int_c = -1;
        }
        this.c();
        this.f();
    }

    public final void b(String string, int n2) {
        this.var_javax_microedition_lcdui_Font_a.stringWidth("x");
        this.var_java_lang_String_a = string;
        this.h = this.var_javax_microedition_lcdui_Font_a.stringWidth(this.var_java_lang_String_a);
        this.i = n2;
        this.b();
    }

    public final void a(int n2, String string, int n3, int n4) {
        this.var_int_arr_c[n2] = n3;
        this.var_int_arr_d[n2] = n4;
        this.var_java_lang_String_arr_b[n2] = string;
        this.var_boolean_arr_a[n2] = true;
        this.c();
    }

    private void c() {
        if (this.var_int_c != -1) {
            this.var_java_util_Vector_a.elementAt(this.var_int_c);
        }
        Object var1_1 = null;
        for (int i2 = 0; i2 < 2; ++i2) {
            int n2 = i2 == 0 ? 0 : 1;
            this.a(this.var_java_lang_String_arr_b[i2], n2);
        }
    }

    public final boolean boolean_a(int n2) {
        if (n2 < 0 || n2 >= this.var_java_util_Vector_a.size()) {
            return false;
        }
        return ((h)this.var_java_util_Vector_a.elementAt((int)n2)).var_byte_a != 0;
    }

    public final void a(int n2, boolean bl) {
        ((h)this.var_java_util_Vector_a.elementAt((int)n2)).var_boolean_a = bl;
    }

    public final int int_a(int n2) {
        return ((h)this.var_java_util_Vector_a.elementAt((int)n2)).var_int_a;
    }

    public final void a(int n2, int n3) {
        ((h)this.var_java_util_Vector_a.elementAt((int)n2)).var_int_a = n3;
    }

    public final void a(int n2, String string) {
        h h2 = (h)this.var_java_util_Vector_a.elementAt(n2);
        h2.var_c_arr_a[0] = new c(string, h2.var_c_arr_a[0].d, h2.var_c_arr_a[0].var_int_a, h2.var_c_arr_a[0].var_int_arr_a);
    }

    private int int_b(int n2) {
        int n3 = 0;
        for (int i2 = 0; i2 < n2; ++i2) {
            h h2 = (h)this.var_java_util_Vector_a.elementAt(i2);
            n3 += this.a(h2) + 2;
        }
        return n3;
    }

    private int int_c(int n2) {
        h h2 = (h)this.var_java_util_Vector_a.elementAt(n2);
        return this.int_b(n2) + this.a(h2);
    }

    private int a(h h2) {
        return h2.var_c_arr_a[h2.var_int_a].e + 4;
    }

    private int int_d(int n2) {
        for (int i2 = n2 - 1; i2 >= 0; --i2) {
            if (!this.boolean_a(i2)) continue;
            return i2;
        }
        return -1;
    }

    private int int_e(int n2) {
        for (int i2 = n2 + 1; i2 < this.var_java_util_Vector_a.size(); ++i2) {
            if (!this.boolean_a(i2)) continue;
            return i2;
        }
        return -1;
    }

    private void d() {
        if (this.var_java_util_Vector_a.size() == 0) {
            return;
        }
        int n2 = this.int_d(this.var_int_c);
        int n3 = this.m;
        if (n2 == -1) {
            n3 -= 20;
        } else {
            int n4 = this.int_b(n2);
            int n5 = this.int_c(n2);
            if (n3 <= n4) {
                this.void_b(n2);
            } else if (n5 > n3 - 20) {
                this.void_b(n2);
                n3 = this.m;
            } else {
                n3 -= 20;
            }
        }
        if (n3 < 0) {
            n3 = 0;
        }
        this.m = n3;
    }

    private void e() {
        int n2;
        if (this.var_java_util_Vector_a.size() == 0) {
            return;
        }
        int n3 = this.int_e(this.var_int_c);
        int n4 = this.m;
        if (n3 == -1) {
            n4 += 20;
        } else {
            n2 = this.int_b(n3);
            int n5 = this.int_c(n3);
            if (n4 + this.s > n5) {
                this.void_b(n3);
            } else if (n2 < n4 + this.s + 20) {
                this.void_b(n3);
                n4 = this.m;
            } else {
                n4 += 20;
            }
        }
        n2 = this.int_c(this.var_java_util_Vector_a.size() - 1);
        if (n2 <= this.s) {
            n4 = 0;
        } else if (n4 > n2 - this.s) {
            n4 = n2 - this.s;
        }
        this.m = n4;
    }

    private void f() {
        if (this.var_int_c == -1) {
            return;
        }
        int n2 = this.int_b(this.var_int_c);
        int n3 = this.int_c(this.var_int_c);
        if (n2 < this.m) {
            this.m = n2;
        } else if (n3 > this.m + this.s) {
            this.m = n3 - this.s;
        }
        if (this.g != -1) {
            f.var_int_arr_b[this.g] = this.m;
        }
    }

    public final void void_c(int n2) {
        if (!j.boolean_a(this.n)) {
            return;
        }
        h h2 = this.var_int_c != -1 ? (h)this.var_java_util_Vector_a.elementAt(this.var_int_c) : null;
        if (h2 != null && !h2.var_boolean_a) {
            h2 = null;
        }
        int n3 = h2 != null ? (int)h2.var_byte_a : -1;
        int n4 = -1;
        int n5 = -1;
        switch (n2) {
            case 5: 
            case 6: 
            case 7: 
            case 31: {
                int n6;
                boolean bl = false;
                if (n2 == 6) {
                    n6 = 1;
                } else if (n2 == 31) {
                    n6 = 1;
                } else {
                    n6 = 0;
                    if (n3 == 2) {
                        ++h2.var_int_a;
                        if (h2.var_int_a >= h2.var_c_arr_a.length) {
                            h2.var_int_a = 0;
                        }
                    }
                }
                if (!this.var_boolean_arr_a[n6]) break;
                if (this.var_int_arr_c[n6] != 0) {
                    n4 = this.var_int_arr_c[n6];
                    n5 = this.var_int_arr_d[n6];
                    break;
                }
                if (h2 == null) break;
                n4 = h2.var_short_a;
                n5 = h2.b;
                break;
            }
            case 3: {
                if (n3 != 2) break;
                --h2.var_int_a;
                if (h2.var_int_a < 0) {
                    h2.var_int_a = h2.var_c_arr_a.length - 1;
                }
                n4 = h2.var_short_a;
                n5 = h2.b;
                break;
            }
            case 4: {
                if (n3 != 2) break;
                ++h2.var_int_a;
                if (h2.var_int_a >= h2.var_c_arr_a.length) {
                    h2.var_int_a = 0;
                }
                n4 = h2.var_short_a;
                n5 = h2.b;
                break;
            }
            case 30: {
                break;
            }
            case 1: {
                this.d();
                break;
            }
            case 2: {
                this.e();
            }
        }
        if (n4 != -1) {
            if (n4 == 1) {
                j.a(f.f_a(n5));
                return;
            }
            this.n = j.a(n4, this);
        }
    }

    public final void a(int n2, int n3, char c2) {
        throw new RuntimeException("Unsupported operation");
    }

    public final void void_e(int n2) {
        int n3;
        int n4;
        int n5;
        if (this.var_int_c != -1) {
            this.var_java_util_Vector_a.elementAt(this.var_int_c);
            Object var2_2 = null;
        }
        if ((n5 = (n4 = o.af - 4) - (n3 = this.i != -1 ? b.a(this.i, 2) + 2 : 0)) < this.h) {
            if (this.j >= 3000) {
                if (this.l > 0) {
                    this.k = (this.j - 3000) * 20 / 1000;
                    if (this.k > this.h - n5) {
                        this.k = this.h - n5;
                        this.j = 0;
                        this.l = -1;
                    }
                } else {
                    this.k = this.h - n5 - (this.j - 3000) * 20 / 1000;
                    if (this.k <= 0) {
                        this.k = 0;
                        this.j = 0;
                        this.l = 1;
                    }
                }
            }
            this.j += n2;
        }
    }

    public final void c(Graphics graphics) {
        int n2;
        int n3;
        graphics.setColor(72734);
        graphics.fillRect(0, 0, o.af, o.ag);
        if (var_m_a != null) {
            var_m_a.a(graphics, this.g);
        }
        if (this.var_boolean_a) {
            graphics.setColor(1984073);
            graphics.fillRect(0, 0, o.af, this.var_int_d);
        }
        int n4 = 0;
        if (this.i != -1) {
            n4 = b.a(this.i, 2) + 2;
            b.a(2 + b.a(this.i, 4), this.o + 2 + b.a(this.i, 5), this.i, graphics);
        }
        int n5 = 2 + n4;
        int n6 = o.af - 4;
        graphics.setFont(this.var_javax_microedition_lcdui_Font_a);
        graphics.setClip(n5, this.o, n6 - n4, this.var_int_d);
        if (this.h > n6 || this.i != -1) {
            graphics.setColor(0);
            graphics.drawString(this.var_java_lang_String_a, n5 - this.k + 1, this.o + 2 + 1, 20);
            graphics.setColor(0xFFFFFF);
            graphics.drawString(this.var_java_lang_String_a, n5 - this.k, this.o + 2, 20);
        } else {
            graphics.setColor(0);
            graphics.drawString(this.var_java_lang_String_a, (o.af >> 1) + 1, this.o + 2 + 1, 17);
            graphics.setColor(0xFFFFFF);
            graphics.drawString(this.var_java_lang_String_a, o.af >> 1, this.o + 2, 17);
        }
        graphics.setClip(0, 0, o.af, o.ag);
        if (this.var_boolean_b) {
            graphics.setColor(1984073);
            graphics.fillRect(0, o.ag - this.e, o.af, this.e);
        }
        if (var_int_a != -1 && this.m > 0) {
            n3 = b.a(var_int_a, 4) - (b.a(var_int_a, 2) >> 1);
            n2 = b.a(var_int_a, 5) - b.a(var_int_a, 3);
            b.a(n3 += this.p + (this.r >> 1), n2 += this.q - 2, var_int_a, graphics);
        }
        if (var_int_b != -1 && !this.var_java_util_Vector_a.isEmpty() && this.m < this.int_c(this.var_java_util_Vector_a.size() - 1) - this.s) {
            n3 = b.a(var_int_b, 4) - (b.a(var_int_b, 2) >> 1);
            n2 = b.a(var_int_b, 5);
            b.a(n3 += this.p + (this.r >> 1), n2 += this.q + this.s + 2, var_int_b, graphics);
        }
        graphics.setClip(this.p, this.q, this.r, this.s);
        for (n3 = 0; n3 < this.var_java_util_Vector_a.size(); ++n3) {
            h h2 = (h)this.var_java_util_Vector_a.elementAt(n3);
            int n7 = this.int_b(n3);
            if (n7 > this.m + this.s) {
                return;
            }
            int n8 = this.a(h2);
            int n9 = n7 + n8;
            if (n9 < this.m) continue;
            int n10 = this.p;
            int n11 = this.q + n7 - this.m;
            if (n3 == this.var_int_c) {
                graphics.setColor(1984073);
                graphics.fillRect(n10, n11, this.r, n8);
                graphics.setColor(7901844);
                graphics.drawRect(n10, n11, this.r - 1, n8 - 1);
            }
            int n12 = h2.var_boolean_a ? (n3 == this.var_int_c ? 16743680 : 0xFFFFFF) : (n3 == this.var_int_c ? 0x888888 : 0x888888);
            graphics.setColor(0);
            h2.var_c_arr_a[h2.var_int_a].var_boolean_a = false;
            h2.var_c_arr_a[h2.var_int_a].a(graphics, n10 + 2 + 1, n11 + 2 + 1);
            graphics.setColor(n12);
            h2.var_c_arr_a[h2.var_int_a].var_boolean_a = true;
            h2.var_c_arr_a[h2.var_int_a].a(graphics, n10 + 2, n11 + 2);
        }
    }

    public static final void a(m m2) {
        var_m_a = m2;
    }

    public static final f f_a(int n2) {
        int n3 = var_int_arr_a[n2];
        try {
            DataInputStream dataInputStream = new DataInputStream(j.var_javax_microedition_midlet_MIDlet_a.getClass().getResourceAsStream("/m"));
            f f2 = null;
            dataInputStream.readInt();
            for (int i2 = 0; i2 <= n2; ++i2) {
                int n4;
                short s;
                int n5;
                int n6;
                boolean bl = i2 == n2;
                short s2 = dataInputStream.readShort();
                short s3 = dataInputStream.readShort();
                dataInputStream.readInt();
                if (bl) {
                    f2 = new f((String)b.java_lang_Object_a(s2), s3);
                    new f((String)b.java_lang_Object_a(s2), s3).g = n2;
                }
                int n7 = dataInputStream.readInt();
                for (n6 = 0; n6 < n7; ++n6) {
                    n5 = dataInputStream.readByte();
                    s2 = dataInputStream.readShort();
                    s = dataInputStream.readShort();
                    n4 = dataInputStream.readShort();
                    --n5;
                    if (!bl) continue;
                    f2.a(n5, (String)b.java_lang_Object_a(s2), (int)s, n4);
                }
                n6 = dataInputStream.readShort();
                for (n5 = 0; n5 < n6; ++n5) {
                    int n8;
                    int n9;
                    byte by = dataInputStream.readByte();
                    s = by;
                    n4 = by != 2 ? 1 : dataInputStream.readShort();
                    c[] cArray = new c[n4];
                    for (n9 = 0; n9 < n4; ++n9) {
                        int[] nArray;
                        s2 = dataInputStream.readShort();
                        s3 = dataInputStream.readShort();
                        int n10 = dataInputStream.readInt();
                        if (!bl) continue;
                        if (s3 != -1) {
                            int[] nArray2 = new int[1];
                            nArray = nArray2;
                            nArray2[0] = s3;
                        } else {
                            nArray = null;
                        }
                        int[] nArray3 = nArray;
                        cArray[n9] = new c((String)b.java_lang_Object_a(s2), f2.f, n10, nArray3);
                    }
                    n9 = dataInputStream.readShort();
                    int n11 = n8 = s != 2 ? (int)dataInputStream.readShort() : -1;
                    if (!bl) continue;
                    f2.a(cArray, s, n9, n8);
                }
            }
            dataInputStream.close();
            f2.void_b(n3);
            if (var_m_a != null) {
                var_m_a.a(f2, n2);
            }
            return f2;
        }
        catch (IOException iOException) {
            return null;
        }
    }

    static {
        var_int_a = -1;
        var_int_b = -1;
        var_m_a = null;
    }
}

