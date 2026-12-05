/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Graphics
 *  javax.microedition.lcdui.Image
 *  javax.microedition.rms.RecordStore
 */
import javax.microedition.lcdui.Graphics;
import javax.microedition.lcdui.Image;
import javax.microedition.rms.RecordStore;

public final class m {
    private static int var_int_k;
    private static int var_int_l;
    private static int var_int_m;
    private static Object var_java_lang_Object_a;
    private static int var_int_n;
    private boolean var_boolean_c = false;
    private boolean var_boolean_d = true;
    private o var_o_a = null;
    public int var_int_a = 1;
    public boolean var_boolean_a = false;
    public static a var_a_a;
    private static byte var_byte_b;
    private static long var_long_b;
    public static final String[] var_java_lang_String_arr_a;
    public static final byte[] var_byte_arr_a;
    public static final byte[] var_byte_arr_b;
    public static final short[] var_short_arr_a;
    private static final byte[] s;
    public static final byte[] var_byte_arr_c;
    private static g[] var_g_arr_a;
    public static final int[] var_int_arr_a;
    public static int var_int_b;
    private boolean var_boolean_e = false;
    public static final byte[] var_byte_arr_d;
    public static final int[] var_int_arr_b;
    public static final byte[] var_byte_arr_e;
    public static final int[] var_int_arr_c;
    public static final byte[] var_byte_arr_f;
    public static final byte[] var_byte_arr_g;
    public static final short[] var_short_arr_b;
    public static final byte[] var_byte_arr_h;
    public static final byte[] var_byte_arr_i;
    public static final short[] var_short_arr_c;
    public static short[] var_short_arr_d;
    public static final byte[] var_byte_arr_j;
    public static final byte[] var_byte_arr_k;
    public static final byte[] var_byte_arr_l;
    public static final byte[] var_byte_arr_m;
    public static final short[] var_short_arr_e;
    public static final short[] var_short_arr_f;
    public static final byte[] var_byte_arr_n;
    public static final short[] var_short_arr_g;
    public static final short[] var_short_arr_h;
    public static final short[] var_short_arr_i;
    public static final short[] var_short_arr_j;
    public static final byte[] o;
    public static final byte[] p;
    public static final byte[] q;
    public static final int[] var_int_arr_d;
    public static final int[] var_int_arr_e;
    public static final short[] var_short_arr_k;
    public static final short[] var_short_arr_l;
    public static final byte[] r;
    public static final short[] var_short_arr_m;
    public static final short[] var_short_arr_n;
    public static int[] var_int_arr_f;
    public static int var_int_c;
    public static final int var_int_d;
    public static int[] var_int_arr_g;
    private static int[] var_int_arr_i;
    private static int[] var_int_arr_j;
    private static int[] var_int_arr_k;
    private static int[] var_int_arr_l;
    public static Image var_javax_microedition_lcdui_Image_a;
    private static int[] var_int_arr_m;
    public static int[] var_int_arr_h;
    public static int var_int_e;
    public static long var_long_a;
    public static int var_int_f;
    public static int var_int_g;
    public static int var_int_h;
    public static int var_int_i;
    public static byte var_byte_a;
    public static boolean var_boolean_b;
    public static int var_int_j;

    public m() {
        a.E();
    }

    private f f_a(int n2) {
        f f2 = new f((String)(n2 == -1 ? "Language" : b.java_lang_Object_a(9)), -1);
        f2.a(0, (String)(n2 == -1 ? "OK" : b.java_lang_Object_a(0)), 4, -1);
        if (n2 >= 0) {
            f2.a(1, (String)b.java_lang_Object_a(2), 1, 1);
        }
        String[] stringArray = b.java_lang_String_arr_a();
        String string = System.getProperty("microedition.locale");
        if (string != null) {
            string = string.substring(0, 2);
        }
        for (int i2 = 0; i2 < stringArray.length; ++i2) {
            int n3 = stringArray[i2].indexOf(59);
            if (n3 == -1) {
                n3 = stringArray[i2].length();
            }
            f2.a(new c(stringArray[i2].substring(0, n3), f2.f, 3), -1);
            if (i2 != n2 && (n3 >= stringArray[i2].length() || n2 != -1 || !stringArray[i2].substring(n3 + 1).startsWith(string))) continue;
            f2.void_b(i2);
            n2 = i2;
        }
        return f2;
    }

    /*
     * WARNING - Removed try catching itself - possible behaviour change.
     */
    public final void void_a(int n2) {
        switch (n2) {
            case 1: {
                k.a(false);
                try {
                    var_int_k = j.byte_arr_a("lang")[0];
                }
                catch (Exception exception) {
                    var_int_k = -1;
                }
                j.a(var_int_k == -1 ? 3 : 5, this);
                b.java_lang_Object_a(3);
                b.java_lang_Object_a(4);
                Object object = var_java_lang_Object_a;
                synchronized (object) {
                    var_int_l = 4;
                    if (var_int_m == 5) {
                        j.a(8, this);
                    }
                }
                b.java_lang_Object_a(2);
                f.a(this);
                f.var_int_a = 223;
                f.var_int_b = 224;
                this.g();
                this.i();
                object = var_java_lang_Object_a;
                synchronized (object) {
                    while (var_int_m <= 4) {
                        try {
                            var_java_lang_Object_a.wait();
                        }
                        catch (InterruptedException interruptedException) {}
                    }
                }
                if (k.boolean_a()) {
                    this.f();
                }
                object = var_java_lang_Object_a;
                synchronized (object) {
                    var_int_l = 5;
                    while (var_int_m < 7) {
                        try {
                            var_java_lang_Object_a.wait();
                        }
                        catch (InterruptedException interruptedException) {}
                    }
                    this.h();
                    while (!(j.o_a() instanceof f)) {
                        try {
                            Thread.sleep(50L);
                        }
                        catch (InterruptedException interruptedException) {}
                    }
                    b.void_b(3);
                    b.void_b(4);
                    return;
                }
            }
            case 2: {
                this.var_boolean_d = false;
                if (this.var_int_a == 1) {
                    this.var_boolean_c = true;
                    return;
                }
                this.var_boolean_c = false;
                if (this.var_int_a == 3) {
                    a.h();
                    this.var_o_a = null;
                } else {
                    this.var_o_a = j.o_a();
                }
                j.a(null);
                k.void_a();
                return;
            }
            case 3: {
                if (this.var_boolean_c) {
                    return;
                }
                if (this.var_int_a == 3) {
                    j.a(10, this);
                    return;
                }
                this.h();
                return;
            }
            case 4: {
                k.void_a();
            }
        }
    }

    /*
     * WARNING - Removed try catching itself - possible behaviour change.
     */
    public final void a(int n2, Object object) {
        f f2 = null;
        if (object instanceof f) {
            f2 = (f)object;
        }
        switch (n2) {
            case 9: {
                j.void_a();
                return;
            }
            case 22: {
                j.a(f.f_a(5));
                return;
            }
            case 2: {
                int n3 = f2.int_a(f2.var_int_c);
                k.a(n3 == 1);
                if (k.boolean_a()) {
                    j.a(l.l_a(-1));
                    this.f();
                    var_int_b = 23;
                    a.var_short_d = (short)-1;
                    j.a(25, null);
                    j.a(f2);
                } else {
                    j.a(26, null);
                }
                return;
            }
            case 3: {
                j.a(this.f_a(var_int_k));
                return;
            }
            case 4: {
                var_int_k = f2.var_int_c;
                try {
                    j.a(new byte[]{(byte)var_int_k}, "lang");
                }
                catch (Exception exception) {}
            }
            case 5: {
                j.a(l.l_a(-1));
                b.void_a(var_int_k);
                b.void_b(0);
                b.java_lang_Object_a(0);
                if (var_int_l == 5) {
                    j.a(f.f_a(1));
                    return;
                }
                Object object2 = var_java_lang_Object_a;
                synchronized (object2) {
                    var_int_m = 3;
                    var_int_m = 4;
                    j.a(f.f_a(2));
                    return;
                }
            }
            case 6: 
            case 7: {
                Object object3 = var_java_lang_Object_a;
                synchronized (object3) {
                    k.a(n2 == 6);
                    var_int_m = 5;
                    var_java_lang_Object_a.notify();
                    var_int_n = var_int_l == 4 ? 0 : -1;
                }
            }
            case 8: {
                Object object3;
                if (var_int_n < 2) {
                    var_int_m = 6;
                    object3 = new int[]{-1, 227, 228};
                    int[] nArray = new int[]{0xFFFFFF, 0xFFFFFF, 0};
                    int[] nArray2 = new int[]{0, 2500, 3000};
                    o o2 = var_int_n == 1 ? e.e_a(0xFFFFFF) : l.a((int)object3[++var_int_n], nArray[var_int_n]);
                    if (var_int_n > 0) {
                        if (o2 instanceof e) {
                            ((e)o2).var_int_a = 8;
                            ((e)o2).var_boolean_a = true;
                            ((e)o2).void_a(nArray2[var_int_n]);
                        } else {
                            ((l)o2).var_int_a = 8;
                            ((l)o2).var_boolean_a = true;
                            ((l)o2).void_a(nArray2[var_int_n]);
                        }
                    }
                    j.a(o2);
                    return;
                }
                if (j.o_a() instanceof l) {
                    ((l)j.o_a()).var_int_a = -1;
                }
                object3 = var_java_lang_Object_a;
                synchronized (object3) {
                    var_int_m = 7;
                    if (var_int_l == 5) {
                        var_java_lang_Object_a.notify();
                    }
                    return;
                }
            }
            case 23: 
            case 24: {
                a.var_boolean_b = n2 != 23;
            }
            case 21: {
                a.void_a();
                this.a();
                var_byte_b = (byte)6;
                a.var_short_c = (short)24;
            }
            case 11: {
                if (n2 == 11) {
                    if (a.var_boolean_i) {
                        var_byte_b = (byte)10;
                    }
                    if (a.var_boolean_j) {
                        var_byte_b = (byte)11;
                    }
                }
            }
            case 10: {
                this.var_int_a = 1;
                j.a(l.l_a(-1));
                while (!(j.o_a() instanceof l)) {
                    try {
                        Thread.sleep(50L);
                    }
                    catch (InterruptedException interruptedException) {}
                }
                if (n2 == 21) {
                    this.j();
                } else {
                    this.e(a.var_byte_a);
                }
                this.i();
                this.h();
                return;
            }
            case 17: 
            case 18: {
                a.var_boolean_f = n2 == 18;
                j.a(f.f_a(16));
                return;
            }
            case 27: {
                if (!a.var_boolean_a) {
                    j.a(f.f_a(6));
                    return;
                }
            }
            case 12: 
            case 14: {
                byte by;
                this.var_int_a = 1;
                if (n2 == 12) {
                    a.var_boolean_a = false;
                    this.var_boolean_a = false;
                    a.var_byte_a = by = (byte)f2.var_int_c;
                } else {
                    by = a.var_byte_a;
                }
                if (a.var_byte_b == 4 || a.var_byte_b == 3) {
                    byte by2 = a.var_byte_c;
                    a.var_byte_b = a.var_byte_c;
                    a.var_byte_c = by2;
                }
                this.f(by);
                this.b(by);
                return;
            }
            case 16: {
                this.var_int_a = 1;
                j.a(l.l_a(-1));
                k.void_a();
                while (!(j.o_a() instanceof l)) {
                    try {
                        Thread.sleep(50L);
                    }
                    catch (InterruptedException interruptedException) {}
                }
                this.e(a.var_byte_a);
                return;
            }
            case 28: {
                return;
            }
            case 15: {
                this.var_int_a = 1;
                j.a(l.l_a(-1));
                j.a(f.f_a(3));
                this.var_int_a = 2;
                return;
            }
            case 20: {
                int n4;
                if (!a.var_boolean_f) {
                    for (n4 = 0; n4 < var_byte_arr_c.length; ++n4) {
                        if (a.var_byte_a != var_byte_arr_c[n4]) continue;
                        j.a(f.f_a(12));
                        var_int_b = 25;
                        j.a(25, (Object)"");
                        return;
                    }
                }
                if (a.var_byte_w >= 0) {
                    j.a(f.f_a(12));
                    var_int_b = 25;
                    j.a(25, (Object)"");
                    return;
                }
            }
            case 19: {
                int n4;
                for (n4 = 0; n4 < s.length; ++n4) {
                    if (a.var_byte_a == 14) {
                        j.a(f.f_a(7));
                        return;
                    }
                    if (a.var_byte_a != s[n4]) continue;
                    j.a(f.f_a(6));
                    return;
                }
                j.a(f.f_a(9));
                return;
            }
            case 25: {
                if (!this.var_boolean_d) {
                    this.var_boolean_d = true;
                    return;
                }
                if (j.o_a() instanceof f || j.o_a() instanceof l) {
                    if (var_int_b == -1) {
                        j.a(26, null);
                    }
                    if (var_int_b == a.var_short_d) break;
                    k.void_a();
                    a.var_short_d = (byte)var_int_b;
                    if (object != null) {
                        k.a(var_int_b, 1);
                        return;
                    }
                    k.a(var_int_b, -1);
                    return;
                }
                if (a.var_short_c == a.var_short_d) break;
                if (a.var_short_c == -1) {
                    j.a(26, null);
                }
                k.void_a();
                a.var_short_d = a.var_short_c;
                k.a(a.var_short_c, -1);
                return;
            }
            case 26: {
                k.void_a();
                if (j.o_a() instanceof f) {
                    var_int_b = -1;
                    a.var_short_d = (short)-1;
                    return;
                }
                a.var_short_c = (short)-1;
                a.var_short_d = (short)-1;
            }
        }
    }

    public final void a(f f2, int n2) {
        c c2;
        Object object;
        Object object2;
        int n3 = f2.f;
        if (n2 == 0) {
            if (!this.var_boolean_a) {
                f2.void_a(0);
            }
            var_int_b = 23;
            j.a(25, null);
            f2.void_b(0);
        }
        if (n2 == 9) {
            var_int_b = 27;
            j.a(25, null);
        }
        if (n2 == 1) {
            f2.a(0, k.boolean_a() ? 1 : 0);
            f2.a(new c((String)b.java_lang_Object_a(9), f2.f, 3), 3);
        }
        if (n2 == 15 && a.var_byte_a > 13) {
            f2.a(0, false);
        }
        if (n2 == 10) {
            var_int_b = 30;
            j.a(25, (Object)"");
        }
        if (n2 == 11) {
            var_int_b = 26;
            j.a(25, (Object)"");
        }
        if (n2 == 4) {
            f2.a(0, b.a(21, new String[]{"v1.47"}));
        }
        if (n2 == 3) {
            String string = null;
            string = b.a(33, new String[]{b.java_lang_Object_a(189)});
            object2 = null;
            object = null;
            object2 = b.java_lang_Object_a(191);
            object = b.java_lang_Object_a(193);
            f2.a(new c(new String(string + "\n\n" + (String)object2 + " " + (String)object), n3, 2));
        }
        if (n2 == 16) {
            int n4 = a.var_boolean_f ? 54 : var_short_arr_m[a.var_byte_a];
            object2 = new c((String)b.java_lang_Object_a(n4), n3, 2);
            f2.a((c)object2);
        }
        if (n2 == 6 || n2 == 8 || n2 == 7) {
            c c3 = new c("", n3, 2, new int[]{870 + this.int_a(a.var_byte_a)});
            f2.a(c3);
            c3 = new c((String)b.java_lang_Object_a(61 + this.int_a(a.var_byte_a)), n3, 2);
            f2.a(c3);
            var_int_b = 24;
            j.a(25, (Object)"");
        }
        if (n2 == 13) {
            Object object3 = new c("", n3, 2, new int[]{860 + a.var_byte_z});
            f2.a((c)object3);
            object3 = b.java_lang_Object_a(31 - a.var_byte_arr_k[0]);
            boolean bl = false;
            for (int i2 = 0; i2 < a.var_byte_arr_e.length; ++i2) {
                if (a.var_byte_arr_e[i2] <= 0) continue;
                bl = true;
                break;
            }
            object = "";
            if (!bl) {
                object = b.java_lang_Object_a(50);
            }
            c2 = a.var_byte_a < 14 ? new c(b.a(40, new String[]{"" + (a.var_byte_a + 1), object3, "" + a.var_int_r, object, b.java_lang_Object_a(24 + a.var_byte_z)}), n3, 2) : new c(b.a(40, new String[]{"" + (String)b.java_lang_Object_a(47), object3, "" + a.var_int_r, object, b.java_lang_Object_a(24 + a.var_byte_z)}), n3, 2);
            f2.a(c2);
            for (int i3 = 0; i3 < a.var_byte_arr_e.length; ++i3) {
                if (a.var_byte_arr_e[i3] <= 0) continue;
                String string = "";
                if (a.var_byte_arr_e[i3] > 0) {
                    string = " x " + a.var_byte_arr_e[i3];
                }
                c c4 = new c(string, n3, 2, new int[]{var_int_arr_a[i3]});
                f2.a(c4);
            }
        }
        if (n2 == 14) {
            c c5 = new c("", n3, 2, new int[]{856 + a.var_byte_arr_k[0]});
            byte by = 0;
            byte by2 = 0;
            if (a.var_boolean_b) {
                by = q[a.var_byte_arr_k[0]];
                by2 = o[a.var_byte_arr_k[0]];
            } else {
                by = p[a.var_byte_arr_k[0]];
            }
            c2 = new c(b.a(28, new String[]{b.java_lang_Object_a(31 - a.var_byte_arr_k[0]), var_java_lang_String_arr_a[a.var_byte_arr_k[0]], "" + var_byte_arr_a[a.var_byte_arr_k[0]], "" + var_short_arr_a[a.var_byte_arr_k[0]], "" + var_byte_arr_b[a.var_byte_arr_k[0]], "" + by, "" + by2}), n3, 2);
            f2.a(c5);
            f2.a(c2);
        }
        if (n2 == 11) {
            c c6 = new c("", n3, 2, new int[]{891});
            String string = b.a(39, new String[]{"" + a.var_short_w, "" + a.var_int_s, "" + a.var_int_u, "" + a.var_int_r});
            c c7 = new c(string, n3, 2);
            f2.a(c6);
            f2.a(c7);
            f2.b(b.a(88, new String[]{""}), -1);
        }
        if (n2 == 10) {
            c c8 = new c("", n3, 2, new int[]{892});
            f2.a(c8);
            f2.b((String)b.java_lang_Object_a(89), -1);
        }
        if (n2 == 12) {
            if (!a.var_boolean_f) {
                for (int i4 = 0; i4 < var_byte_arr_c.length; ++i4) {
                    if (a.var_byte_a != var_byte_arr_c[i4]) continue;
                    String string = b.a(32, new String[]{b.java_lang_Object_a(25 + i4), b.java_lang_Object_a(31 - i4)});
                    c c9 = new c(string, n3, 2);
                    f2.a(c9);
                    c9 = new c("", n3, 2, new int[]{861 + i4});
                    f2.a(c9);
                }
            }
            if (a.var_byte_w >= 0) {
                String string = b.a(34, new String[]{b.java_lang_Object_a(35 + a.var_byte_w)});
                c c10 = new c(string, n3, 2);
                f2.a(c10);
                c10 = new c("", n3, 2, new int[]{var_int_arr_a[a.var_byte_w]});
                f2.a(c10);
            }
        }
        if (n2 == 5) {
            c c11 = new c((String)b.java_lang_Object_a(57), n3, 2);
            f2.a(c11);
            c11 = new c((String)b.java_lang_Object_a(55), n3, 2);
            f2.a(c11, 23);
            c11 = new c((String)b.java_lang_Object_a(56), n3, 2);
            f2.a(c11, 24);
            f2.a(0, (String)b.java_lang_Object_a(3), 0, -1);
        }
    }

    public final void a(Graphics graphics, int n2) {
        int n3;
        Graphics graphics2 = n2 == 0 ? var_javax_microedition_lcdui_Image_a.getGraphics() : graphics;
        if (n2 == 9 || n2 == 15) {
            b.a(a.var_short_a + 88, a.var_short_b + 104, 869, graphics2);
        } else if (n2 != 2 && n2 != -1) {
            for (n3 = 0; n3 < o.af; n3 += b.a(893, 2)) {
                for (int i2 = 0; i2 < o.af; i2 += b.a(893, 3)) {
                    b.a(n3, i2, 893, graphics2);
                }
            }
        }
        if (n2 == 0) {
            n3 = 0;
            if (var_long_b != 0L) {
                n3 = (int)(System.currentTimeMillis() - var_long_b);
                if (n3 > 500) {
                    n3 = 500;
                }
                var_long_b = System.currentTimeMillis();
            } else {
                var_long_b = System.currentTimeMillis();
            }
            m.g(n3);
            m.c(graphics2);
        } else {
            var_long_b = 0L;
        }
        if (n2 == 0) {
            graphics.setClip(0, -1, o.af, o.ag - -1 - -1);
            graphics.drawImage(var_javax_microedition_lcdui_Image_a, 0, -1, 20);
        }
    }

    private void f() {
        int n2;
        if (this.var_boolean_e) {
            return;
        }
        this.var_boolean_e = true;
        for (n2 = 0; n2 < var_short_arr_n.length; ++n2) {
            if (var_short_arr_n[n2] <= -1) continue;
            b.java_lang_Object_a(var_short_arr_n[n2]);
        }
        for (n2 = 0; n2 < var_short_arr_n.length; ++n2) {
            if (var_short_arr_n[n2] <= -1) continue;
            k.a((byte[])b.java_lang_Object_b(var_short_arr_n[n2]), (int)var_short_arr_n[n2]);
        }
        for (n2 = 0; n2 < var_short_arr_n.length; ++n2) {
            if (var_short_arr_n[n2] <= -1) continue;
            b.void_b(var_short_arr_n[n2]);
        }
    }

    /*
     * WARNING - Removed try catching itself - possible behaviour change.
     * Loose catch block
     */
    private void g() {
        block12: {
            RecordStore recordStore;
            block11: {
                a.var_byte_a = 0;
                recordStore = null;
                this.var_boolean_a = false;
                recordStore = RecordStore.openRecordStore((String)"game", (boolean)false);
                if (recordStore == null) break block11;
                this.var_boolean_a = true;
            }
            try {
                recordStore.closeRecordStore();
            }
            catch (Exception exception) {}
            break block12;
            catch (Exception exception) {
                try {}
                catch (Throwable throwable) {
                    try {
                        recordStore.closeRecordStore();
                    }
                    catch (Exception exception2) {}
                    throw throwable;
                }
                try {
                    recordStore.closeRecordStore();
                }
                catch (Exception exception3) {}
            }
        }
        if (this.var_boolean_a) {
            a.f();
            return;
        }
        a.void_a();
    }

    public final void a() {
        try {
            j.void_a("game");
            return;
        }
        catch (Exception exception) {
            return;
        }
    }

    private void h() {
        if (this.var_boolean_d && this.var_o_a != null && a.var_short_d > 0 && (a.var_short_d == 23 || a.var_short_d == 27)) {
            k.a(a.var_short_d, -1);
        }
        if (this.var_o_a == null) {
            j.a(f.f_a(var_byte_b));
            var_byte_b = 0;
        } else {
            j.a(this.var_o_a);
            this.var_o_a = null;
            this.var_boolean_d = true;
        }
        this.var_int_a = 2;
        this.var_boolean_c = false;
    }

    private void b(int n2) {
        if (this.var_boolean_c) {
            j.a(10, this);
            return;
        }
        if (!this.var_boolean_a) {
            this.var_boolean_a = true;
        }
        if (!a.var_boolean_a) {
            var_a_a.c();
        }
        var_a_a.i();
        j.a(var_a_a);
        this.var_int_a = 3;
    }

    private void i() {
        b.java_lang_Object_a(11);
        b.java_lang_Object_a(12 + this.int_a(a.var_byte_a));
        b.java_lang_Object_a(10);
        b.java_lang_Object_a(18);
        b.java_lang_Object_a(19);
        b.java_lang_Object_a(17);
        var_javax_microedition_lcdui_Image_a = Image.createImage((int)o.af, (int)(o.ag - -1 - -1));
        m.b();
        System.gc();
    }

    private void j() {
        b.void_b(12 + this.int_a(a.var_byte_a));
        b.void_b(10);
        b.void_b(18);
        b.void_b(19);
        b.void_b(17);
        var_javax_microedition_lcdui_Image_a = null;
        var_g_arr_a = null;
        System.gc();
    }

    private int int_a(int n2) {
        for (int i2 = 0; i2 < s.length; ++i2) {
            if (n2 == s[i2]) {
                return i2;
            }
            if (n2 >= s[i2]) continue;
            return i2 - 1;
        }
        return 0;
    }

    private void c(int n2) {
        var_a_a.void_a(n2);
        if (a.var_boolean_f || n2 > 0) {
            a.void_b(0);
        }
        if (!a.var_boolean_f) {
            if (n2 == 0 && a.var_boolean_b) {
                a.void_b(n2 + 1);
            } else {
                a.void_b(n2 + 2);
            }
        }
        System.gc();
    }

    private void d(int n2) {
        if (a.var_byte_b == 1) {
            b.java_lang_Object_a(6);
            b.java_lang_Object_a(1);
            b.java_lang_Object_a(5);
            b.java_lang_Object_a(8);
            b.java_lang_Object_a(7);
            b.java_lang_Object_a(20);
            b.java_lang_Object_a(21);
            b.java_lang_Object_a(22);
        } else if (a.var_byte_b == 2) {
            b.java_lang_Object_a(1);
            b.java_lang_Object_a(9);
            b.java_lang_Object_a(10);
        }
        System.gc();
    }

    private void e(int n2) {
        if (a.var_byte_c == 1) {
            b.void_b(6);
            b.void_b(1);
            b.void_b(5);
            b.void_b(7);
            b.void_b(8);
            b.void_b(20);
            b.void_b(21);
            b.void_b(22);
        } else if (a.var_byte_c == 2) {
            b.void_b(1);
            b.void_b(9);
            b.void_b(10);
        }
        System.gc();
    }

    private void f(int n2) {
        j.a(l.l_a(-1));
        j.a(26, null);
        while (!(j.o_a() instanceof l)) {
            try {
                Thread.sleep(50L);
            }
            catch (InterruptedException interruptedException) {}
        }
        this.j();
        n2 = a.var_byte_a;
        if (var_a_a == null) {
            var_a_a = new a(this);
        }
        if (!a.var_boolean_a) {
            this.c(n2);
        }
        this.d(n2);
    }

    private static void g(int n2) {
        for (int i2 = 0; i2 < 2; ++i2) {
            var_g_arr_a[i2].a(n2);
            int n3 = i2;
            var_int_arr_m[n3] = var_int_arr_m[n3] + n2;
            if (var_int_arr_m[i2] <= 500) continue;
            var_g_arr_a[i2].a(var_int_arr_i[i2], var_int_c + 7 - i2 * 17, var_int_d, var_int_arr_l[i2], 2, 170, var_int_arr_k[i2], var_int_arr_g[i2] * 16, 0);
            int n4 = i2;
            var_int_arr_m[n4] = var_int_arr_m[n4] - 500;
        }
    }

    private static int[] a(int[] nArray, int n2) {
        if (nArray != null && n2 > 0) {
            int n3;
            int[] nArray2 = new int[n2];
            for (n3 = 0; n3 < n2; ++n3) {
                nArray2[n3] = n3;
            }
            for (n3 = 0; n3 < n2; ++n3) {
                for (int i2 = n3 + 1; i2 < n2; ++i2) {
                    if (nArray[nArray2[n3]] <= nArray[nArray2[i2]]) continue;
                    int n4 = nArray2[n3];
                    nArray2[n3] = nArray2[i2];
                    nArray2[i2] = n4;
                }
            }
            return nArray2;
        }
        return null;
    }

    private static void c(Graphics graphics) {
        int n2;
        graphics.setClip(0, 0, var_javax_microedition_lcdui_Image_a.getWidth(), var_javax_microedition_lcdui_Image_a.getHeight());
        graphics.setColor(0);
        graphics.fillRect(0, 0, var_javax_microedition_lcdui_Image_a.getWidth(), var_javax_microedition_lcdui_Image_a.getHeight());
        int n3 = b.a(890, 2);
        for (n2 = 0; n2 < var_javax_microedition_lcdui_Image_a.getWidth(); n2 += n3) {
            b.a(n2, var_int_d, 890, graphics);
        }
        graphics.setClip(0, 0, var_javax_microedition_lcdui_Image_a.getWidth(), var_int_d);
        for (n2 = 0; n2 < 2; ++n2) {
            int[] nArray = m.a(m.var_g_arr_a[n2].var_int_arr_a, m.var_g_arr_a[n2].f + 1);
            for (int i2 = 0; i2 <= m.var_g_arr_a[n2].f; ++i2) {
                int n4 = m.var_g_arr_a[n2].var_int_arr_b[nArray[i2]] >> 14;
                int n5 = m.var_g_arr_a[n2].var_int_arr_c[nArray[i2]] >> 14;
                int n6 = m.var_g_arr_a[n2].var_int_arr_a[nArray[i2]] / var_int_arr_g[n2];
                if (n6 >= var_int_arr_f.length) {
                    n6 = var_int_arr_f.length - 1;
                }
                b.a(n4, n5, var_int_arr_f[n6], graphics);
            }
            b.a(var_int_c, var_int_d, 889 - n2, graphics);
        }
        graphics.setClip(0, 0, var_javax_microedition_lcdui_Image_a.getWidth(), var_javax_microedition_lcdui_Image_a.getHeight());
        m.a(var_javax_microedition_lcdui_Image_a);
    }

    private static void a(Image image) {
        Graphics graphics = image.getGraphics();
        graphics.setColor(0);
        var_long_a = System.currentTimeMillis();
        boolean bl = false;
        var_int_e = 1;
        int n2 = (int)(System.currentTimeMillis() >> 5);
        if (var_int_h == 1) {
            int n3 = 0;
            while (n3 <= 80) {
                for (int i2 = -((((n2 & 1) << 1) + n3 & 2) + ((n2 - 1 & 2) + (n3 - 1 & 2) >> 1) << 3) - (n2 & 0x1F); i2 < o.af; i2 += var_int_f) {
                    int n4 = var_int_arr_h[(-i2 + 1000 << 3) / (n3 + 1) + n2 & 0x3F];
                    if (n4 <= -n3 || n4 >= n3) {
                        n4 = -n3 - 1;
                    }
                    graphics.setClip(i2, var_int_d + n3, var_int_f, var_int_e);
                    graphics.drawImage(image, 0, 2 * n3 - (n4 << 1), 20);
                }
                var_int_e = 1 + ((n3 += var_int_e) >> var_int_g);
            }
            var_long_a = System.currentTimeMillis() - var_long_a;
            if (var_long_a > 100L) {
                ++var_int_f;
            }
            if (var_int_f < 100 - var_int_g * 10) {
                var_int_f = ++var_int_g + 18;
                return;
            }
        } else {
            if (var_int_i == 0) {
                image.getGraphics().fillRect(0, 0, o.af, o.ag);
            }
            int n5 = 0;
            while (n5 <= 80) {
                int n6 = 1 * var_int_arr_h[(int)((long)(8000 / (n5 + 1)) + (System.currentTimeMillis() >> 5)) & 0x3F];
                if (n6 < -n5 || n6 > n5) {
                    n6 = -n5;
                }
                graphics.setClip(0, var_int_d + n5, o.af, var_int_e);
                graphics.drawImage(image, 0, 2 * n5 - ((n6 >> 1) + n6), 20);
                var_int_e = 1 + ((n5 += var_int_e) >> var_int_g);
            }
            var_long_a = System.currentTimeMillis() - var_long_a;
            if (var_long_a < (long)(740 - var_int_g * 100)) {
                ++var_int_g;
            } else {
                var_int_i = 1;
            }
            if (var_int_g == 8) {
                var_int_g = 5;
                var_int_h = 1;
            }
        }
    }

    public static final void b() {
        var_g_arr_a = new g[2];
        for (int i2 = 0; i2 < 2; ++i2) {
            m.var_int_arr_m[i2] = 0;
            m.var_g_arr_a[i2] = new g(var_int_arr_j[i2], 1, -1, 0, 0, 5, true);
        }
    }

    public final void c() {
        this.d();
        if (var_boolean_b) {
            this.e();
            var_boolean_b = false;
        }
    }

    public final void d() {
        if ((a.var_int_g & 0x20) != 0) {
            if (var_byte_a == 1) {
                c[] cArray = new c[7];
                boolean bl = false;
                cArray[0] = new c(a.a(14, null), 132, 2);
                cArray[1] = new c("", 132, 2);
                cArray[2] = new c(a.a(31 - a.var_byte_arr_k[0], null), 132, 2, new int[]{865});
                cArray[3] = new c(a.a(122, null), 132, 2, new int[]{868});
                cArray[4] = new c(a.a(51, null), 132, 2, new int[]{866});
                cArray[5] = new c(a.a(52, null), 132, 2, new int[]{867});
                cArray[6] = new c(a.a(53, null), 132, 2, new int[]{864});
                d d2 = new d(cArray, 156, var_a_a, (String)b.java_lang_Object_a(3));
                j.a(d2);
            }
            a.var_int_g &= 0xFFFFFFDF;
        }
        if ((a.var_int_g & 0x10) != 0) {
            if ((var_byte_a = (byte)(var_byte_a - 1)) < 0) {
                var_byte_a = (byte)(var_byte_a + 4);
            }
            var_boolean_b = true;
            a.var_int_g &= 0xFFFFFFEF;
        }
        if ((a.var_int_g & 0x40) != 0) {
            if ((var_byte_a = (byte)(var_byte_a + 1)) > 3) {
                var_byte_a = (byte)(var_byte_a - 4);
            }
            var_boolean_b = true;
            a.var_int_g &= 0xFFFFFFBF;
        }
        if ((a.var_int_g & 4) != 0) {
            m.a(true);
            a.var_int_g &= 0xFFFFFFFB;
        }
        if ((a.var_int_g & 0x100) != 0) {
            m.a(false);
            a.var_int_g &= 0xFFFFFEFF;
        }
        if ((a.var_int_g & 0x400) != 0) {
            var_a_a.void_a(a.var_byte_a, (byte)4);
            a.var_int_g &= 0xFFFFFBFF;
        }
        if ((a.var_int_g & 0x800) != 0) {
            var_a_a.void_a(a.var_byte_a, (byte)1);
            a.var_int_g &= 0xFFFFF7FF;
        }
    }

    public static final void a(boolean bl) {
        if (var_byte_a == 1) {
            int n2 = 208 - b.var_short_arr_arr_a[831][3] - b.var_short_arr_arr_a[829][3];
            int n3 = b.var_short_arr_arr_a[830][3];
            if (n2 - n3 > 0) {
                return;
            }
            if (bl) {
                if ((var_int_j += 10) > n3) {
                    var_int_j = n3;
                    return;
                }
            } else if ((var_int_j -= 10) < n2) {
                var_int_j = n2;
            }
            return;
        }
    }

    public final void a(Graphics graphics) {
        short s;
        int n2;
        graphics.setColor(10280);
        graphics.fillRect((int)a.var_short_a, (int)a.var_short_b, 176, 208);
        if (j.o_a() == var_a_a) {
            this.c(graphics, var_byte_a);
        }
        m.b(graphics);
        m.b(graphics, var_byte_a);
        if (var_byte_a == 1 && (n2 = 208 - b.var_short_arr_arr_a[831][3] - b.var_short_arr_arr_a[829][3]) < (s = b.var_short_arr_arr_a[830][3])) {
            m.a(graphics, var_int_j < s, var_int_j > n2);
        }
    }

    public static final void b(Graphics graphics) {
        int n2;
        for (n2 = 0; n2 < 176; n2 += b.var_short_arr_arr_a[830][2]) {
            b.a(a.var_short_a + n2, a.var_short_b, 830, graphics);
        }
        for (n2 = 0; n2 < 176; n2 += b.var_short_arr_arr_a[831][2]) {
            b.a(a.var_short_a + n2, a.var_short_b + 208 - b.var_short_arr_arr_a[831][3], 831, graphics);
        }
        for (n2 = 0; n2 < 208; n2 += b.var_short_arr_arr_a[841][3]) {
            b.a(a.var_short_a, a.var_short_b + n2, 841, graphics);
        }
        for (n2 = 0; n2 < 208; n2 += b.var_short_arr_arr_a[842][3]) {
            b.a(a.var_short_a + 176 - b.var_short_arr_arr_a[842][2], a.var_short_b + n2, 842, graphics);
        }
        b.a(a.var_short_a, a.var_short_b, 843, graphics);
        b.a(a.var_short_a + 176 - b.var_short_arr_arr_a[844][2], a.var_short_b, 844, graphics);
        b.a(a.var_short_a, a.var_short_b + 208 - b.var_short_arr_arr_a[849][3], 849, graphics);
        b.a(a.var_short_a + 176 - b.var_short_arr_arr_a[850][2], a.var_short_b + 208 - b.var_short_arr_arr_a[850][3], 850, graphics);
    }

    public static final void b(Graphics graphics, int n2) {
        int n3 = 88 - 2 * b.var_short_arr_arr_a[832][2];
        for (int i2 = 0; i2 < 4; ++i2) {
            b.a(a.var_short_a + n3 + i2 * b.var_short_arr_arr_a[832][2], a.var_short_b, 832, graphics);
            if (n2 == i2) {
                b.a(a.var_short_a + n3 + ((2 * i2 + 1) * b.var_short_arr_arr_a[832][2] - b.var_short_arr_arr_a[838][2]) / 2, a.var_short_b + (b.var_short_arr_arr_a[832][3] - b.var_short_arr_arr_a[838][3]) / 2 - 1, 833 + i2, graphics);
                continue;
            }
            b.a(a.var_short_a + n3 + ((2 * i2 + 1) * b.var_short_arr_arr_a[832][2] - b.var_short_arr_arr_a[838][2]) / 2, a.var_short_b + (b.var_short_arr_arr_a[832][3] - b.var_short_arr_arr_a[838][3]) / 2 - 1, 837 + i2, graphics);
        }
    }

    public final void c(Graphics graphics, int n2) {
        if (n2 != 1) {
            if (j.o_a() == var_a_a) {
                this.e();
                return;
            }
        } else {
            int n3;
            b.a(a.var_short_a + 88, a.var_short_b + var_int_j, 829, graphics);
            for (n3 = 0; n3 < 3; ++n3) {
                int[] nArray = m.a(a.var_short_arr_x[n3], (int)a.var_short_arr_y[n3]);
                b.a(a.var_short_a + (176 - b.var_short_arr_arr_a[829][2]) / 2 + nArray[0], a.var_short_b + nArray[1] + var_int_j, 864, graphics);
            }
            if (a.var_int_j >= 0) {
                int[] nArray = m.a(a.var_int_j, a.var_int_k);
                b.a(a.var_short_a + (176 - b.var_short_arr_arr_a[829][2]) / 2 + nArray[0], a.var_short_b + nArray[1] + var_int_j, 866, graphics);
            }
            if (a.var_short_A >= 0) {
                int[] nArray = m.a(a.var_short_A, (int)a.var_short_B);
                b.a(a.var_short_a + (176 - b.var_short_arr_arr_a[829][2]) / 2 + nArray[0], a.var_short_b + nArray[1] + var_int_j, 867, graphics);
            }
            for (n3 = 0; n3 < 66; ++n3) {
                if (!a.var_boolean_arr_e[n3] || a.var_byte_arr_E[n3] != 1) continue;
                int n4 = a.var_int_arr_w[n3] >> 8;
                int n5 = a.var_int_arr_x[n3] >> 8;
                int[] nArray = m.a(n4, n5);
                b.a(a.var_short_a + (176 - b.var_short_arr_arr_a[829][2]) / 2 + nArray[0], a.var_short_b + nArray[1] + var_int_j, 868, graphics);
            }
            if ((a.var_int_d & 0x200) > 1) {
                int[] nArray = m.a(a.var_short_t, (int)a.var_short_u);
                b.a(a.var_short_a + (176 - b.var_short_arr_arr_a[829][2]) / 2 + nArray[0], a.var_short_b + nArray[1] + var_int_j, 865, graphics);
            }
        }
    }

    public static final int[] a(int n2, int n3) {
        int n4 = 0;
        int n5 = 0;
        n4 = n2 * b.var_short_arr_arr_a[829][2] / 100 / 12;
        n5 = n3 * b.var_short_arr_arr_a[829][3] / 200 / 12;
        return new int[]{n4, n5};
    }

    public final void e() {
        int n2 = b.var_short_arr_arr_a[830][3];
        int n3 = 208 - b.var_short_arr_arr_a[831][3] - b.var_short_arr_arr_a[829][3];
        boolean bl = false;
        d d2 = null;
        switch (var_byte_a) {
            case 1: {
                if (a.var_short_u / 12 < 100 || n3 - n2 > 0) {
                    var_int_j = n2;
                    break;
                }
                var_int_j = n3;
                break;
            }
            case 2: {
                c c2 = new c("", 132, 2, new int[]{856 + a.var_byte_arr_k[0]});
                byte by = 0;
                byte by2 = 0;
                if (a.var_boolean_b) {
                    by = q[a.var_byte_arr_k[0]];
                    by2 = o[a.var_byte_arr_k[0]];
                } else {
                    by = p[a.var_byte_arr_k[0]];
                }
                c c3 = new c(a.a(28, new String[]{a.a(31 - a.var_byte_arr_k[0], null), var_java_lang_String_arr_a[a.var_byte_arr_k[0]], "" + var_byte_arr_a[a.var_byte_arr_k[0]], "" + var_short_arr_a[a.var_byte_arr_k[0]], "" + var_byte_arr_b[a.var_byte_arr_k[0]], "" + by, "" + by2}), 132, 2);
                c c4 = new c("   ", 132, 2);
                d2 = new d(new c[]{c2, c3, c4}, 208 - n2 - 2 * b.var_short_arr_arr_a[831][3], var_a_a, null);
                new d(new c[]{c2, c3, c4}, 208 - n2 - 2 * b.var_short_arr_arr_a[831][3], var_a_a, null).var_boolean_c = true;
                break;
            }
            case 0: {
                String string = a.a(120, null) + "\n";
                string = a.var_boolean_f ? string + a.a(54, null) : (a.var_int_i == -1 ? string + a.a((int)var_short_arr_m[a.var_byte_a], null) : string + a.a(a.var_int_i, null));
                if (!a.var_java_lang_String_a.equals("")) {
                    string = string + "\n\n" + a.var_java_lang_String_a;
                }
                c c5 = new c(string, 132, 2);
                d2 = new d(new c[]{c5}, 208 - n2 - 2 * b.var_short_arr_arr_a[831][3], var_a_a, null);
                new d(new c[]{c5}, 208 - n2 - 2 * b.var_short_arr_arr_a[831][3], var_a_a, null).var_boolean_c = true;
                break;
            }
            case 3: {
                String string = a.a(31 - a.var_byte_arr_k[0], null);
                boolean bl2 = false;
                for (int i2 = 0; i2 < a.var_byte_arr_e.length; ++i2) {
                    if (a.var_byte_arr_e[i2] <= 0) continue;
                    bl2 = true;
                    break;
                }
                String string2 = "";
                if (!bl2) {
                    string2 = a.a(50, null);
                }
                c c6 = !a.var_boolean_f ? new c(a.a(40, new String[]{"" + (a.var_byte_a + 1), string, "" + a.var_int_r, string2, a.a(24 + a.var_byte_z, null)}), 132, 2) : new c(a.a(40, new String[]{"" + a.a(47, null), string, "" + a.var_int_r, string2, a.a(24 + a.var_byte_z, null)}), 132, 2);
                c[] cArray = null;
                cArray = new c[]{c6};
                d2 = new d(cArray, 208 - n2 - 2 * b.var_short_arr_arr_a[831][3], var_a_a, null);
                new d(cArray, 208 - n2 - 2 * b.var_short_arr_arr_a[831][3], var_a_a, null).var_boolean_c = true;
                d2.a(a.var_byte_arr_e, a.var_byte_z);
                d2.a();
            }
        }
        if (d2 != null) {
            d2.var_boolean_a = false;
            d2.var_boolean_b = true;
            j.a(d2);
            return;
        }
        if (j.o_a() != var_a_a) {
            j.a(var_a_a);
        }
    }

    public static final void a(Graphics graphics, boolean bl, boolean bl2) {
        int n2 = 208 - b.var_short_arr_arr_a[831][3] + 2;
        if (bl) {
            b.a(a.var_short_a + 88, a.var_short_b + n2, 845, graphics);
        } else {
            b.a(a.var_short_a + 88, a.var_short_b + n2, 847, graphics);
        }
        if (bl2) {
            b.a(a.var_short_a + 88, a.var_short_b + n2, 846, graphics);
            return;
        }
        b.a(a.var_short_a + 88, a.var_short_b + n2, 848, graphics);
    }

    static {
        var_int_k = -1;
        var_int_l = 1;
        var_int_m = 1;
        var_java_lang_Object_a = new Object();
        var_int_n = -1;
        var_a_a = null;
        var_byte_b = 0;
        var_java_lang_String_arr_a = new String[]{"U", "S", "T"};
        var_byte_arr_a = new byte[]{11, 13, 16};
        var_byte_arr_b = new byte[]{33, 36, 60};
        var_short_arr_a = new short[]{640, 800, 1100};
        s = new byte[]{0, 1, 8, 13, 14};
        var_byte_arr_c = new byte[]{1, 4, 10};
        var_int_arr_a = new int[]{851, 853, 854, 855};
        var_int_b = 23;
        var_byte_arr_d = new byte[]{40, 20};
        var_int_arr_b = new int[]{5078749, 7513331};
        var_byte_arr_e = new byte[]{50, 75};
        var_int_arr_c = new int[]{10539247, 12047592};
        var_byte_arr_f = new byte[]{3, 3, 4, 4, 44, 44, 45, 45, 88, 88};
        var_byte_arr_g = new byte[]{33, 34, 33, 34, 47, 48, 47, 48, 31, 32};
        var_short_arr_b = new short[]{386, 387, 388, 389, 392, 391, 393, 390, 388, 390};
        short[] sArray = new short[]{820, 354, 366, 362, 342, 350, 366, 357, 378, 354, 374, 369, 338, 345, 381, 333};
        var_byte_arr_h = new byte[]{6, 6, 7, 7, 8, 3};
        var_byte_arr_i = new byte[]{3, 3, 3, 4, 4};
        var_short_arr_c = new short[]{209, 211, 208, 210};
        short[] sArray2 = new short[]{-1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1};
        short[] sArray3 = new short[]{-1, -1, -1, -1};
        short[] sArray4 = new short[]{-1, -1, -1, -1, -1, -1};
        var_short_arr_d = new short[]{163, 163, 112, 114, 111, 113};
        int[] nArray = new int[]{0xFFFFFF, 0xFF0000, 65280};
        var_byte_arr_j = new byte[]{0, 25, 50, 75, 100};
        var_byte_arr_k = new byte[]{6, 8, 14, 2, 10, 30, 3, 7, 11};
        var_byte_arr_l = new byte[]{120, 72, 51, 72, 45, 30, 45, 30, 23};
        var_byte_arr_m = new byte[]{15, 18, 21, 18, 18, 18, 12, 12, 12};
        var_short_arr_e = new short[]{0, 0, 0, 1000, 5000, 6000, 1000, 2000, 4000};
        var_short_arr_f = new short[]{0, 0, 0, 1500, 10000, 18000, 2000, 6000, 10000};
        var_byte_arr_n = new byte[]{0, 1, 2, 3, 4, 5, 6, 7, 8, 3, 4, 5, 6, 7, 8};
        var_short_arr_g = new short[]{82, 83, 84, 85, 86, 86};
        var_short_arr_h = new short[]{0, 10, 40, 80, 120};
        var_short_arr_i = new short[]{10, 30, 40, 40, 2};
        var_short_arr_j = new short[]{192, 193, 194, 195, 196, 197, 198, 199, 200, 201, 202, 203, 204, 205, 206, 207};
        o = new byte[]{0, 1, 3};
        p = new byte[]{6, 9, 12};
        q = new byte[]{4, 6, 8};
        var_int_arr_d = new int[]{60000, 120000, 180000, 240000};
        var_int_arr_e = new int[]{20000, 40000, 60000, 80000};
        short[] sArray5 = new short[]{297, 301, 291};
        int[] nArray2 = new int[]{10406105, 13361904, 13361904, 5604006, 5604006, 3371914};
        int[] nArray3 = new int[]{5746648, 4559281, 3371914, 2906727, 2441540};
        var_short_arr_k = new short[]{233, 234, 235, 236, 237};
        var_short_arr_l = new short[]{67, 69, 70, 73, 76, 77, 80};
        r = new byte[]{32, 33, 34, 35, 36, 38, 39, 37, 44, 41, 42, 43, 40, 46, 45, 47};
        var_short_arr_m = new short[]{67, 68, 69, 71, 72, 70, 77, 74, 75, 76, 73, 79, 78, 80, -1};
        var_short_arr_n = new short[]{23, 24, 25, 26, 27, 28, 29, 30};
        var_int_c = o.af >> 2;
        var_int_d = 5 * o.ag >> 3;
        var_int_arr_k = new int[]{40, 40};
        var_int_arr_f = new int[]{887, 886, 886, 886, 886, 886, 885, 884, 883, 882, 881, 880, 879, 878, 877, 876, 875};
        var_int_arr_g = new int[]{500, 600};
        var_int_arr_i = new int[]{1, 1};
        var_int_arr_j = new int[]{70, 70};
        var_int_arr_l = new int[]{7, 10};
        var_int_arr_h = new int[]{16, 14, 12, 10, 8, 7, 6, 5, 4, 3, 2, 1, 0, -1, -2, -3, -4, -5, -6, -6, -7, -7, -8, -8, -9, -9, -10, -10, -11, -11, -12, -12, -13, -13, -13, -14, -14, -15, -15, -15, -16, -16, -16, -15, -15, -14, -14, -13, -12, -11, -10, -9, -8, -7, -6, -5, -4, -3, -2, -1, 0, 2, 6, 10};
        var_int_arr_m = new int[2];
        var_int_e = 1;
        var_long_a = 0L;
        var_int_f = 8;
        var_int_g = 5;
        var_int_h = 0;
        var_int_i = 0;
        var_byte_a = 1;
        var_boolean_b = false;
        var_int_j = 0;
    }
}

