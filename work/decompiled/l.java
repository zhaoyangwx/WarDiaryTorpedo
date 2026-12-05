/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Graphics
 */
import javax.microedition.lcdui.Graphics;

public final class l
extends o {
    private int var_int_b = 0;
    private boolean var_boolean_b = true;
    private boolean var_boolean_c = false;
    private int var_int_c = 100;
    private int d = 0;
    private int e = 1;
    private int f;
    public int var_int_a = -1;
    public boolean var_boolean_a = false;
    private int g = -1;
    private int h = -1;
    private c var_c_a = null;
    private int i = 0;

    private l() {
    }

    public static final l l_a(int n2) {
        l l2 = new l();
        new l().h = n2;
        l2.var_boolean_c = true;
        return l2;
    }

    public static final l a(int n2, int n3) {
        l l2 = new l();
        new l().h = n2;
        l2.var_boolean_c = true;
        l2.i = n3;
        return l2;
    }

    public final void void_a(int n2) {
        this.f = this.var_int_b = 0;
        this.g = n2;
    }

    public final void T() {
        this.f = this.var_int_b = 0;
        this.var_boolean_b = true;
    }

    public final void void_c(int n2) {
        if (this.var_int_a != -1 && this.var_boolean_a) {
            j.a(this.var_int_a, this);
        }
    }

    public final void void_e(int n2) {
        this.var_int_b += n2;
        if (this.var_int_a != -1 && this.g != -1 && this.var_int_b > this.g) {
            j.a(this.var_int_a, this);
        }
        if (this.var_boolean_c && this.e != 0) {
            if (this.var_int_b - this.f >= 4000) {
                this.f = this.var_int_b;
                this.e = -this.e;
            }
            this.d = this.var_int_c * (this.var_int_b - this.f) / 4000;
            if (this.e < 0) {
                this.d = this.var_int_c - this.d;
            }
        }
        try {
            Thread.sleep(100L);
            return;
        }
        catch (InterruptedException interruptedException) {
            return;
        }
    }

    public final void c(Graphics graphics) {
        int n2 = -4;
        if (this.h != -1) {
            n2 = -4 + (b.a(this.h, 3) + 4);
        }
        if (this.var_c_a != null) {
            n2 += this.var_c_a.e + 4;
        }
        if (this.var_boolean_c) {
            n2 += 12;
        }
        int n3 = 0;
        n3 = this.h != -1 && this.var_boolean_c && b.a(this.h, 3) + 4 > o.ag - 8 - -1 - 3 ? o.ag - b.a(this.h, 3) : o.ag - n2 >> 1;
        if (this.var_boolean_b) {
            graphics.setColor(this.i);
            graphics.setClip(0, 0, o.af << 1, o.ag << 1);
            graphics.fillRect(0, 0, o.af << 1, o.ag << 1);
        }
        if (this.h != -1) {
            if (this.var_boolean_b) {
                b.a((o.af - b.a(this.h, 2) >> 1) + b.a(this.h, 4), n3 + b.a(this.h, 5), this.h, graphics);
            }
            n3 += b.a(this.h, 3) + 4;
        }
        if (this.var_c_a != null) {
            if (this.var_boolean_b) {
                graphics.setColor(0);
                this.var_c_a.a(graphics, 0, n3);
            }
            n3 += this.var_c_a.e + 4;
        }
        if (this.var_boolean_c) {
            if (n3 > o.ag - 8 - -1 - 3) {
                n3 = o.ag - 8 - -1 - 3;
            }
            int n4 = (o.af >> 1) - 50;
            int n5 = ((this.d << 8) / this.var_int_c * 100 >> 8) - 4;
            graphics.setClip(n4, n3, 100, 8);
            graphics.setColor(7901844);
            graphics.drawRect(n4, n3, 99, 7);
            graphics.setColor(1984073);
            graphics.fillRect(n4 + 1, n3 + 1, 98, 6);
            graphics.setClip(n4 + 2, n3, 96, 8);
            graphics.setColor(7901844);
            if (this.e != 0) {
                graphics.fillRect(n4 - 4 + n5, n3 + 2, 8, 4);
            } else {
                graphics.fillRect(n4 + 2, n3 + 2, n5, 4);
            }
        }
        this.var_boolean_b = false;
    }
}

