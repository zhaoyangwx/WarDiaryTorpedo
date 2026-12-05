/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.lcdui.Graphics
 *  javax.microedition.lcdui.Image
 */
import java.io.DataInputStream;
import java.io.FilterInputStream;
import java.io.IOException;
import java.io.InputStream;
import javax.microedition.lcdui.Graphics;
import javax.microedition.lcdui.Image;

public final class b {
    private static Object[] var_java_lang_Object_arr_a;
    private static Object[] var_java_lang_Object_arr_b;
    public static short[][] var_short_arr_arr_a;
    private static short[][] var_short_arr_arr_b;
    private static short[][] var_short_arr_arr_c;
    private static int var_int_a;
    private static int var_int_b;
    private static int var_int_c;

    private b() {
    }

    public static final void void_a() {
        var_java_lang_Object_arr_b = new Object[48];
        var_short_arr_arr_a = new short[907][];
    }

    private static synchronized Object[] java_lang_Object_arr_a() {
        if (var_java_lang_Object_arr_a != null) {
            return var_java_lang_Object_arr_a;
        }
        Object[] objectArray = new Object[3];
        String[] stringArray = new String[48];
        int[] nArray = new int[48];
        int[] nArray2 = new int[48];
        try {
            DataInputStream dataInputStream = new DataInputStream(j.var_javax_microedition_midlet_MIDlet_a.getClass().getResourceAsStream("/h"));
            for (int i2 = 0; i2 < 48; ++i2) {
                nArray[i2] = dataInputStream.readInt();
                stringArray[i2] = dataInputStream.readUTF();
                nArray2[i2] = dataInputStream.readInt();
            }
            dataInputStream.close();
        }
        catch (IOException iOException) {}
        objectArray[0] = nArray;
        objectArray[1] = stringArray;
        objectArray[2] = nArray2;
        var_java_lang_Object_arr_a = objectArray;
        return objectArray;
    }

    public static final synchronized short[] short_arr_a(int n2) {
        if (var_short_arr_arr_c == null) {
            var_short_arr_arr_c = new short[1][];
            b.var_short_arr_arr_c[0] = new short[1];
            var_short_arr_arr_b = new short[18][];
            try {
                InputStream inputStream = j.var_javax_microedition_midlet_MIDlet_a.getClass().getResourceAsStream("/g");
                if (inputStream != null) {
                    DataInputStream dataInputStream = new DataInputStream(inputStream);
                    for (int i2 = 0; i2 < 18; ++i2) {
                        short[] sArray = new short[dataInputStream.readShort()];
                        for (int i3 = 0; i3 < sArray.length; ++i3) {
                            sArray[i3] = dataInputStream.readShort();
                        }
                        b.var_short_arr_arr_b[i2] = sArray;
                    }
                    dataInputStream.close();
                }
            }
            catch (IOException iOException) {}
        }
        return var_short_arr_arr_c[n2];
    }

    public static final void void_a(int n2) {
        var_int_a = n2;
    }

    private static void a(DataInputStream dataInputStream, int n2) throws IOException {
        int n3 = 0;
        while (n3 < n2) {
            n3 = dataInputStream.skipBytes(n2 - n3);
        }
    }

    private static byte[] a(DataInputStream dataInputStream, byte[] byArray, int n2) throws IOException {
        int n3 = 0;
        while (n3 < n2) {
            n3 = dataInputStream.read(byArray, n3, n2 - n3);
        }
        return byArray;
    }

    public static final synchronized Object java_lang_Object_a(int n2) {
        b.short_arr_a((int)0)[0] = (short)n2;
        return b.java_lang_Object_arr_a(0);
    }

    public static final synchronized Object[] java_lang_Object_arr_a(int n2) {
        Object[] objectArray = b.java_lang_Object_arr_a();
        String[] stringArray = (String[])objectArray[1];
        int[] nArray = (int[])objectArray[0];
        int[] nArray2 = (int[])objectArray[2];
        short[] sArray = b.short_arr_a(n2);
        Object[] objectArray2 = new Object[sArray.length];
        String[] stringArray2 = new String[sArray.length];
        try {
            int n3;
            int n4 = 0;
            String string = "";
            FilterInputStream filterInputStream = null;
            for (n3 = 0; n3 < sArray.length; ++n3) {
                short s = sArray[n3];
                if (s < 0 || s > 48) continue;
                if (var_java_lang_Object_arr_b[s] != null && s != 0) {
                    objectArray2[n3] = var_java_lang_Object_arr_b[s];
                    continue;
                }
                if (!stringArray[s].equals(string)) {
                    if (filterInputStream != null) {
                        filterInputStream.close();
                    }
                    filterInputStream = new DataInputStream(j.var_javax_microedition_midlet_MIDlet_a.getClass().getResourceAsStream("/" + stringArray[s]));
                    n4 = 0;
                }
                int n5 = nArray[s] - n4;
                b.a((DataInputStream)filterInputStream, n5);
                n4 += n5;
                stringArray2[n3] = b.a((DataInputStream)filterInputStream, s, nArray2[s]);
                if (stringArray2[n3] == null) {
                    objectArray2[n3] = var_java_lang_Object_arr_b[s];
                }
                n4 += nArray2[s];
                string = stringArray[s];
            }
            if (filterInputStream != null) {
                filterInputStream.close();
            }
            for (n3 = 0; n3 < stringArray2.length; ++n3) {
                if (stringArray2[n3] == null) continue;
                objectArray2[n3] = Image.createImage((String)("/" + stringArray2[n3]));
                b.var_java_lang_Object_arr_b[sArray[n3]] = objectArray2[n3];
            }
        }
        catch (IOException iOException) {}
        return objectArray2;
    }

    private static String a(DataInputStream dataInputStream, int n2, int n3) throws IOException {
        if (n2 < 1) {
            String[] stringArray = new String[6];
            int[] nArray = new int[6];
            for (int i2 = 0; i2 < 6; ++i2) {
                stringArray[i2] = dataInputStream.readUTF();
                nArray[i2] = dataInputStream.readInt();
            }
            b.a(dataInputStream, nArray[var_int_a]);
            if (var_java_lang_Object_arr_b[0] == null) {
                b.var_java_lang_Object_arr_b[0] = new String[194];
            }
            String[] stringArray2 = (String[])var_java_lang_Object_arr_b[0];
            for (int i3 = 0; i3 < 194; ++i3) {
                if (var_int_b == -1 || i3 >= var_int_b && i3 <= var_int_c) {
                    stringArray2[i3] = dataInputStream.readUTF();
                } else {
                    dataInputStream.readUTF();
                }
                if (var_int_c != -1 && i3 > var_int_c) break;
            }
            var_int_b = -1;
            var_int_c = -1;
        } else if (n2 < 23) {
            int n4;
            Object object;
            int n5 = 0;
            int n6 = dataInputStream.readShort();
            short s = dataInputStream.readShort();
            n5 = 0 + ((s - n6) * 12 + 4);
            for (int i4 = n6; i4 < s; ++i4) {
                object = new short[7];
                for (n4 = 0; n4 < 6; ++n4) {
                    object[n4] = dataInputStream.readShort();
                }
                object[6] = (short)n2;
                b.var_short_arr_arr_a[i4] = (short[])object;
            }
            byte[] byArray = new byte[8];
            object = "";
            for (n4 = 0; n4 < 8; ++n4) {
                byArray[n4] = dataInputStream.readByte();
                if (byArray[n4] == 0) continue;
                object = (String)object + (char)byArray[n4];
            }
            n5 += 8;
            if (!((String)object).equals("")) {
                b.a(dataInputStream, n3 - n5);
                return object;
            }
            byte[] byArray2 = new byte[n3 - n5];
            byArray2 = b.a(dataInputStream, byArray2, byArray2.length);
            b.var_java_lang_Object_arr_b[n2] = Image.createImage((byte[])byArray2, (int)0, (int)byArray2.length);
        } else {
            byte[] byArray = new byte[n3];
            byArray = b.a(dataInputStream, byArray, n3);
            b.var_java_lang_Object_arr_b[n2] = byArray;
        }
        return null;
    }

    public static final synchronized void void_b(int n2) {
        b.short_arr_a((int)0)[0] = (short)n2;
        b.c(0);
    }

    public static final synchronized void c(int n2) {
        short[] sArray = b.short_arr_a(n2);
        for (int i2 = 0; i2 < sArray.length; ++i2) {
            short s = sArray[i2];
            if (s < 23 && s > 0) {
                for (int i3 = 0; i3 < var_short_arr_arr_a.length; ++i3) {
                    short[] sArray2 = var_short_arr_arr_a[i3];
                    if (sArray2 == null || sArray2[6] != s) continue;
                    b.var_short_arr_arr_a[i3] = null;
                }
                b.var_java_lang_Object_arr_b[s] = null;
                continue;
            }
            b.var_java_lang_Object_arr_b[s] = null;
        }
        System.gc();
    }

    public static final Object java_lang_Object_b(int n2) {
        return var_java_lang_Object_arr_b[n2];
    }

    public static final String java_lang_String_a(int n2) {
        return ((String[])b.java_lang_Object_b(0))[n2];
    }

    public static final String a(int n2, String[] stringArray) {
        int n3;
        Object object = b.java_lang_Object_a(n2);
        String string = "";
        int n4 = 0;
        while (true) {
            n3 = n4;
            if ((n4 = ((String)object).indexOf(37, n4)) == -1) break;
            string = string + ((String)object).substring(n3, n4);
            string = string + stringArray[((String)object).charAt(n4 + 1) - 49];
            n4 += 2;
        }
        string = string + ((String)object).substring(n3, ((String)object).length());
        return string;
    }

    public static final synchronized String[] java_lang_String_arr_a() {
        String[] stringArray = new String[6];
        Object[] objectArray = b.java_lang_Object_arr_a();
        String string = ((String[])objectArray[1])[0];
        int n2 = ((int[])objectArray[0])[0];
        try {
            DataInputStream dataInputStream = new DataInputStream(j.var_javax_microedition_midlet_MIDlet_a.getClass().getResourceAsStream("/" + string));
            b.a(dataInputStream, n2);
            for (int i2 = 0; i2 < 6; ++i2) {
                stringArray[i2] = dataInputStream.readUTF();
                dataInputStream.readInt();
            }
            dataInputStream.close();
        }
        catch (IOException iOException) {}
        return stringArray;
    }

    public static final short[] short_arr_b(int n2) {
        return var_short_arr_arr_b[n2];
    }

    public static final int a(int n2, int n3) {
        return var_short_arr_arr_a[n2][n3];
    }

    public static final void a(int n2, int n3, int n4, int n5, Graphics graphics) {
        short[] sArray = b.short_arr_b(n5);
        b.a(n2, n3, sArray[n4], graphics);
    }

    public static final void a(int n2, int n3, int n4, Graphics graphics) {
        short[] sArray = var_short_arr_arr_a[n4];
        int n5 = n2 -= sArray[4];
        int n6 = n3 -= sArray[5];
        int n7 = graphics.getClipX();
        int n8 = graphics.getClipY();
        int n9 = graphics.getClipWidth();
        int n10 = graphics.getClipHeight();
        int n11 = sArray[2];
        int n12 = sArray[3];
        if (n2 < n7) {
            n11 -= n7 - n2;
            n2 = n7;
        }
        if (n3 < n8) {
            n12 -= n8 - n3;
            n3 = n8;
        }
        if (n2 + n11 > n9 + n7) {
            n11 = n9 + n7 - n2;
        }
        if (n3 + n12 > n10 + n8) {
            n12 = n10 + n8 - n3;
        }
        if (n11 > 0 && n12 > 0) {
            graphics.setClip(n2, n3, n11, n12);
            graphics.drawImage((Image)var_java_lang_Object_arr_b[sArray[6]], n5 - sArray[0], n6 - sArray[1], 20);
            graphics.setClip(n7, n8, n9, n10);
        }
    }

    static {
        var_int_a = 0;
        var_int_b = -1;
        var_int_c = -1;
    }
}

