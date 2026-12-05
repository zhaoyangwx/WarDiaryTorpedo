/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Graphics
 */
import javax.microedition.lcdui.Graphics;

public class o {
    public static int af = 176;
    public static int ag = 208;
    public String[] a = new String[2];
    public int ah = 1;

    public final void a(String string, int n2) {
        if (j.var_n_a == null) {
            return;
        }
        this.a[n2] = string;
        if (this == j.var_o_a) {
            j.var_n_a.a(string, n2);
        }
    }

    public final void g(int n2) {
        if (j.var_n_a == null) {
            return;
        }
        this.ah = n2;
        if (this == j.var_o_a) {
            j.var_n_a.var_int_a = n2;
        }
    }

    public void c(Graphics graphics) {
    }

    public void void_c(int n2) {
    }

    public void void_d(int n2) {
    }

    public void a(int n2, int n3, char c2) {
    }

    public void T() {
    }

    public void void_e(int n2) {
    }
}

