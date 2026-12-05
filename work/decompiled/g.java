/*
 * Decompiled with CFR 0.152.
 */
public final class g {
    private static int h = 360;
    private static short[] var_short_arr_a;
    private static boolean var_boolean_a;
    public int[] var_int_arr_a;
    public int[] var_int_arr_b;
    public int[] var_int_arr_c;
    public int[] var_int_arr_d;
    public int[] var_int_arr_e;
    public int var_int_a;
    public int var_int_b;
    public int var_int_c;
    public int var_int_d;
    public int var_int_e;
    public int f;
    public int g;

    public g(int n2, int n3, int n4, int n5, int n6, int n7, boolean bl) {
        if (!var_boolean_a) {
            g.a();
            var_boolean_a = true;
        }
        this.var_int_arr_a = new int[n2];
        this.var_int_arr_b = new int[n2];
        this.var_int_arr_c = new int[n2];
        this.var_int_arr_d = new int[n2];
        this.var_int_arr_e = new int[n2];
        this.g = n2;
        this.var_int_a = n3;
        this.var_int_b = n4;
        this.var_int_c = n5 << 8;
        this.var_int_d = n6 << 8;
        this.var_int_e = n7;
        this.f = -1;
    }

    private static void a() {
        int n2;
        int n3 = h;
        int n4 = n2 = n3 * 100000 / 2 / 314159;
        int n5 = n3 * n4;
        int n6 = 0;
        int n7 = 0;
        while (n6 < h) {
            int n8 = n7 / n4;
            n7 += (n5 -= n8) / n4;
            g.var_short_arr_a[n6++] = (short)n8;
        }
    }

    public final void a(int n2, int n3, int n4, int n5, int n6, int n7, int n8, int n9, int n10) {
        if (1 + n2 + this.f > this.g) {
            n2 = this.g - this.f - 1;
        }
        int n11 = n3 * 16384;
        int n12 = n4 * 16384;
        for (int i2 = 0; i2 < n2; ++i2) {
            int n13;
            int n14 = (n13 += (n13 -= (n13 = n7 + a.int_a() % (n8 / 2 + 1)) >= 360 ? 360 : 0) < 0 ? 360 : 0) + 90 >= 360 ? n13 - 270 : n13 + 90;
            int n15 = n6 != 0 ? n5 + a.int_a() % n6 : n5;
            ++this.f;
            this.var_int_arr_a[this.f] = n10 != 0 ? n9 + a.int_a() % n10 : n9;
            this.var_int_arr_b[this.f] = n11;
            this.var_int_arr_c[this.f] = n12;
            this.var_int_arr_d[this.f] = n15 * var_short_arr_a[n13];
            this.var_int_arr_e[this.f] = n15 * var_short_arr_a[n14];
        }
    }

    public final void a(int n2, int n3, int n4, int n5, int n6, int n7, int n8, int n9, int n10, int n11, int n12) {
        for (int i2 = 0; i2 < n2; ++i2) {
            int n13 = n3 + Math.abs(a.int_a() % (n5 - n3 + 1));
            int n14 = n4 + Math.abs(a.int_a() % (n6 - n4 + 1));
            this.a(1, n13, n14, n7, n8, n9, n10, n11, n12);
        }
    }

    public final void a(int n2) {
        for (int i2 = 0; i2 < this.f + 1; ++i2) {
            int n3 = this.var_int_arr_a[i2] - n2;
            if (n3 < 1) {
                if (i2 == this.f) {
                    --this.f;
                    continue;
                }
                this.var_int_arr_a[i2] = this.var_int_arr_a[this.f];
                this.var_int_arr_b[i2] = this.var_int_arr_b[this.f];
                this.var_int_arr_c[i2] = this.var_int_arr_c[this.f];
                this.var_int_arr_d[i2] = this.var_int_arr_d[this.f];
                this.var_int_arr_e[i2] = this.var_int_arr_e[this.f];
                --this.f;
                --i2;
                continue;
            }
            this.var_int_arr_a[i2] = n3;
            if (this.var_int_e != 0) {
                int n4 = i2;
                this.var_int_arr_d[n4] = this.var_int_arr_d[n4] - (this.var_int_arr_d[i2] * this.var_int_e * n2 >> 14);
                int n5 = i2;
                this.var_int_arr_e[n5] = this.var_int_arr_e[n5] - (this.var_int_arr_e[i2] * this.var_int_e * n2 >> 14);
            }
            int n6 = i2;
            this.var_int_arr_d[n6] = this.var_int_arr_d[n6] + this.var_int_a * n2;
            int n7 = i2;
            this.var_int_arr_e[n7] = this.var_int_arr_e[n7] + this.var_int_b * n2;
            int n8 = i2;
            this.var_int_arr_b[n8] = this.var_int_arr_b[n8] + ((this.var_int_arr_d[i2] + this.var_int_c) * n2 >> 4);
            int n9 = i2;
            this.var_int_arr_c[n9] = this.var_int_arr_c[n9] + ((this.var_int_arr_e[i2] + this.var_int_d) * n2 >> 4);
        }
    }

    static {
        var_short_arr_a = new short[h];
        var_boolean_a = false;
    }
}

