/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Graphics
 */
import javax.microedition.lcdui.Graphics;

public final class e
extends o {
    private static final int[] var_int_arr_a;
    private static byte var_byte_a;
    private static int var_int_b;
    private static int c;
    private static byte var_byte_b;
    private static final int d;
    private int e = 0;
    public int var_int_a = -1;
    public boolean var_boolean_a = false;
    private int f = -1;
    private static int g;

    private e() {
    }

    public static final e e_a(int n2) {
        e e2 = new e();
        g = n2;
        return e2;
    }

    public final void void_a(int n2) {
        this.e = 0;
        this.f = n2;
    }

    public final void T() {
        this.e = 0;
    }

    public final void void_c(int n2) {
        if (this.var_int_a != -1 && this.var_boolean_a) {
            j.a(this.var_int_a, this);
        }
    }

    public final void void_e(int n2) {
        int n3;
        this.e += n2;
        if (this.var_int_a != -1 && this.f != -1 && this.e > this.f) {
            j.a(this.var_int_a, this);
        }
        if ((n3 = n2 * d / 120) < 1) {
            n3 = 1;
        }
        if (var_byte_a <= var_int_arr_a.length - 1) {
            var_int_b = var_byte_b == 0 ? (var_int_b -= n3) : (var_int_b += n3);
            if (var_byte_b == 0) {
                if (var_int_b <= var_int_arr_a[var_byte_a]) {
                    var_byte_b = 1;
                    var_byte_a = (byte)(var_byte_a + 1);
                }
            } else if (var_int_b >= var_int_arr_a[var_byte_a]) {
                var_byte_b = 0;
                var_byte_a = (byte)(var_byte_a + 1);
            }
            if (var_byte_a == var_int_arr_a.length) {
                var_int_b = o.af >> 1;
            }
        }
        try {
            Thread.sleep(20L);
            return;
        }
        catch (InterruptedException interruptedException) {
            return;
        }
    }

    public final void c(Graphics graphics) {
        graphics.setColor(g);
        graphics.fillRect(0, 0, o.af, o.ag);
        if (var_byte_a == var_int_arr_a.length) {
            b.a(var_int_b, c, 227, graphics);
            return;
        }
        b.a(var_int_b, c, 226, graphics);
    }

    static {
        var_int_arr_a = new int[]{o.af / 3 + 10, (o.af / 3 << 1) - 10, (o.af >> 1) - 10, o.af >> 1};
        var_byte_a = 0;
        var_int_b = o.af + (o.af >> 1);
        c = o.ag >> 1;
        var_byte_b = 0;
        d = o.af;
    }
}

