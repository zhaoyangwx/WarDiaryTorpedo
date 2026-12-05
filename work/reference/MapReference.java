import java.io.*; import java.security.*;
public class MapReference {
static byte[][] var_byte_arr_arr_b; static byte[] var_byte_arr_y=new byte[9];
static int var_short_E=50,var_short_F=100,var_int_W=24,var_short_U=12,var_short_V=6,var_short_W=18;
static short var_short_r,var_short_s; static byte var_byte_L,var_byte_M,var_byte_N,var_byte_O,var_byte_P,var_byte_Q,var_byte_R,var_byte_S,var_byte_T;
static boolean var_boolean_G;
static short[] var_short_arr_C = {333, 334, 335, 336, 333, 334, 335, 336, 337};
static short[] var_short_arr_D = {333, 823, 354, 360, 358, 355, 366, 370, 372, 367, 378, 382, 384, 379, 342, 348, 346, 343, 362, 364, 365, 363, 374, 376, 377, 375, 338, 340, 341, 339, 350, 353, 352, 351, 368, 371, 373, 369, 380, 383, 385, 381, 344, 349, 347, 345, 356, 361, 359, 357, 824, 825, 820, 821, 822};
public static void void_c(int n2, int n3) {
        MapReference.var_byte_arr_y[0] = (byte)(var_byte_arr_arr_b[n2][n3] >> 6 & 3);
        MapReference.var_byte_arr_y[1] = (byte)(var_byte_arr_arr_b[n2][n3] >> 4 & 3);
        MapReference.var_byte_arr_y[2] = (byte)(var_byte_arr_arr_b[n2 + 1][n3] >> 6 & 3);
        MapReference.var_byte_arr_y[3] = (byte)(var_byte_arr_arr_b[n2][n3] >> 2 & 3);
        MapReference.var_byte_arr_y[4] = (byte)(var_byte_arr_arr_b[n2][n3] & 3);
        MapReference.var_byte_arr_y[5] = (byte)(var_byte_arr_arr_b[n2 + 1][n3] >> 2 & 3);
        MapReference.var_byte_arr_y[6] = (byte)(var_byte_arr_arr_b[n2][n3 + 1] >> 6 & 3);
        MapReference.var_byte_arr_y[7] = (byte)(var_byte_arr_arr_b[n2][n3 + 1] >> 4 & 3);
        MapReference.var_byte_arr_y[8] = (byte)(var_byte_arr_arr_b[n2 + 1][n3 + 1] >> 6 & 3);
    }
public static int int_b(int n2, int n3) {
        var_boolean_G = false;
        if (n2 < 0 || n2 >= var_short_E - 1 || n3 < 0 || n3 >= var_short_F - 1) {
            return -1;
        }
        MapReference.void_c(n2, n3);
        int n4 = 0;
        int n5 = 0;
        int n6 = 0;
        for (int i2 = 0; i2 < var_byte_arr_y.length; ++i2) {
            if (var_byte_arr_y[i2] == 0) {
                n6 = (short)(n6 + 1);
                continue;
            }
            if (var_byte_arr_y[i2] == 1) {
                n5 = (short)(n5 + 1);
                continue;
            }
            if (var_byte_arr_y[i2] != 2) continue;
            n4 = (short)(n4 + 1);
        }
        if (n4 == 0 && n5 == 0 && n6 == 0) {
            return -1;
        }
        var_boolean_G = true;
        if (n4 > n5) {
            if (n4 > n6) {
                return var_short_arr_D[1];
            }
            return var_short_arr_D[51];
        }
        if (n5 > n6) {
            return var_short_arr_D[50];
        }
        return var_short_arr_D[51];
    }
public static int int_c(int n2, int n3) {
        var_boolean_G = false;
        if (n2 < 0 || n2 >= var_short_E - 1 || n3 < 0 || n3 >= var_short_F - 1) {
            return -1;
        }
        MapReference.var_byte_arr_y[0] = (byte)(var_byte_arr_arr_b[n2][n3] >> 6 & 3);
        var_boolean_G = true;
        switch (var_byte_arr_y[0]) {
            case 0: {
                return var_short_arr_D[51];
            }
            case 1: {
                return var_short_arr_D[50];
            }
            case 2: {
                return var_short_arr_D[1];
            }
        }
        return MapReference.int_b(n2, n3);
    }
public static void a(int n2, int n3, int[] nArray) {
        nArray[0] = -1;
        nArray[1] = -1;
        nArray[2] = -1;
        var_byte_L = (byte)(var_byte_arr_arr_b[n2][n3] >> 6 & 3);
        var_byte_M = (byte)(var_byte_arr_arr_b[n2][n3] >> 4 & 3);
        var_byte_N = (byte)(var_byte_arr_arr_b[n2 + 1][n3] >> 6 & 3);
        var_byte_O = (byte)(var_byte_arr_arr_b[n2][n3] >> 2 & 3);
        var_byte_P = (byte)(var_byte_arr_arr_b[n2][n3] & 3);
        var_byte_Q = (byte)(var_byte_arr_arr_b[n2 + 1][n3] >> 2 & 3);
        var_byte_R = (byte)(var_byte_arr_arr_b[n2][n3 + 1] >> 6 & 3);
        var_byte_S = (byte)(var_byte_arr_arr_b[n2][n3 + 1] >> 4 & 3);
        var_byte_T = (byte)(var_byte_arr_arr_b[n2 + 1][n3 + 1] >> 6 & 3);
        if (var_byte_L == 3 && var_byte_R == 3 && var_byte_N == 3 && var_byte_T == 3) {
            var_boolean_G = false;
            nArray[0] = var_short_arr_C[n2 * n3 % var_short_arr_C.length];
            return;
        }
        nArray[0] = MapReference.int_c(n2, n3);
        if (var_byte_L != 3 && var_byte_R != 3 && var_byte_N != 3 && var_byte_T != 3) {
            return;
        }
        if (var_byte_L == 3 && var_byte_R != 3 && var_byte_N != 3 && var_byte_T != 3) {
            if (var_byte_M != 3 && var_byte_O != 3) {
                nArray[1] = var_short_arr_D[2];
                return;
            }
            if (var_byte_M == 3 && var_byte_O != 3) {
                nArray[1] = var_short_arr_D[3];
                return;
            }
            if (var_byte_M != 3 && var_byte_O == 3) {
                nArray[1] = var_short_arr_D[4];
                return;
            }
            if (var_byte_M != 3 || var_byte_O != 3) return;
            nArray[1] = var_short_arr_D[5];
            return;
        }
        if (var_byte_L != 3 && var_byte_N == 3 && var_byte_R != 3 && var_byte_T != 3) {
            if (var_byte_M != 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[6];
                return;
            }
            if (var_byte_M == 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[7];
                return;
            }
            if (var_byte_M != 3 && var_byte_Q == 3) {
                nArray[1] = var_short_arr_D[8];
                return;
            }
            nArray[1] = var_short_arr_D[9];
            return;
        }
        if (var_byte_L != 3 && var_byte_N != 3 && var_byte_R != 3 && var_byte_T == 3) {
            if (var_byte_Q != 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[10];
                return;
            }
            if (var_byte_Q == 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[11];
                return;
            }
            if (var_byte_Q != 3 && var_byte_S == 3) {
                nArray[1] = var_short_arr_D[12];
                return;
            }
            nArray[1] = var_short_arr_D[13];
            return;
        }
        if (var_byte_L != 3 && var_byte_N != 3 && var_byte_R == 3 && var_byte_T != 3) {
            if (var_byte_O != 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[14];
                return;
            }
            if (var_byte_O == 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[15];
                return;
            }
            if (var_byte_O != 3 && var_byte_S == 3) {
                nArray[1] = var_short_arr_D[16];
                return;
            }
            nArray[1] = var_short_arr_D[17];
            return;
        }
        if (var_byte_L == 3 && var_byte_N == 3 && var_byte_R != 3 && var_byte_T != 3) {
            if (var_byte_O != 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[18];
                return;
            }
            if (var_byte_O == 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[19];
                return;
            }
            if (var_byte_O != 3 && var_byte_Q == 3) {
                nArray[1] = var_short_arr_D[20];
                return;
            }
            nArray[1] = var_short_arr_D[21];
            return;
        }
        if (var_byte_L != 3 && var_byte_N == 3 && var_byte_R != 3 && var_byte_T == 3) {
            if (var_byte_M != 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[22];
                return;
            }
            if (var_byte_M == 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[23];
                return;
            }
            if (var_byte_M != 3 && var_byte_S == 3) {
                nArray[1] = var_short_arr_D[24];
                return;
            }
            nArray[1] = var_short_arr_D[25];
            return;
        }
        if (var_byte_L != 3 && var_byte_N != 3 && var_byte_R == 3 && var_byte_T == 3) {
            if (var_byte_O != 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[26];
                return;
            }
            if (var_byte_O == 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[27];
                return;
            }
            if (var_byte_O != 3 && var_byte_Q == 3) {
                nArray[1] = var_short_arr_D[28];
                return;
            }
            nArray[1] = var_short_arr_D[29];
            return;
        }
        if (var_byte_L == 3 && var_byte_N != 3 && var_byte_R == 3 && var_byte_T != 3) {
            if (var_byte_M != 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[30];
                return;
            }
            if (var_byte_M == 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[31];
                return;
            }
            if (var_byte_M != 3 && var_byte_S == 3) {
                nArray[1] = var_short_arr_D[32];
                return;
            }
            nArray[1] = var_short_arr_D[33];
            return;
        }
        if (var_byte_L == 3 && var_byte_N == 3 && var_byte_R != 3 && var_byte_T == 3) {
            if (var_byte_O != 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[34];
                return;
            }
            if (var_byte_O == 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[35];
                return;
            }
            if (var_byte_O != 3 && var_byte_S == 3) {
                nArray[1] = var_short_arr_D[36];
                return;
            }
            nArray[1] = var_short_arr_D[37];
            return;
        }
        if (var_byte_L != 3 && var_byte_N == 3 && var_byte_R == 3 && var_byte_T == 3) {
            if (var_byte_M != 3 && var_byte_O != 3) {
                nArray[1] = var_short_arr_D[38];
                return;
            }
            if (var_byte_M == 3 && var_byte_O != 3) {
                nArray[1] = var_short_arr_D[39];
                return;
            }
            if (var_byte_M != 3 && var_byte_O == 3) {
                nArray[1] = var_short_arr_D[40];
                return;
            }
            nArray[1] = var_short_arr_D[41];
            return;
        }
        if (var_byte_L == 3 && var_byte_N != 3 && var_byte_R == 3 && var_byte_T == 3) {
            if (var_byte_M != 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[42];
                return;
            }
            if (var_byte_M == 3 && var_byte_Q != 3) {
                nArray[1] = var_short_arr_D[43];
                return;
            }
            if (var_byte_M != 3 && var_byte_Q == 3) {
                nArray[1] = var_short_arr_D[44];
                return;
            }
            nArray[1] = var_short_arr_D[45];
            return;
        }
        if (var_byte_L == 3 && var_byte_N == 3 && var_byte_R == 3 && var_byte_T != 3) {
            if (var_byte_Q != 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[46];
                return;
            }
            if (var_byte_Q == 3 && var_byte_S != 3) {
                nArray[1] = var_short_arr_D[47];
                return;
            }
            if (var_byte_Q != 3 && var_byte_S == 3) {
                nArray[1] = var_short_arr_D[48];
                return;
            }
            nArray[1] = var_short_arr_D[49];
            return;
        }
        if (var_byte_P != 3) {
            if (var_byte_R != 3) {
                nArray[1] = var_byte_Q != 3 && var_byte_S != 3 ? var_short_arr_D[10] : (var_byte_Q == 3 && var_byte_S != 3 ? var_short_arr_D[11] : (var_byte_Q != 3 && var_byte_S == 3 ? var_short_arr_D[12] : var_short_arr_D[13]));
                if (var_byte_M != 3 && var_byte_O != 3) {
                    nArray[2] = var_short_arr_D[2];
                    return;
                }
                if (var_byte_M == 3 && var_byte_O != 3) {
                    nArray[2] = var_short_arr_D[3];
                    return;
                }
                if (var_byte_M != 3 && var_byte_O == 3) {
                    nArray[2] = var_short_arr_D[4];
                    return;
                }
                if (var_byte_M != 3 || var_byte_O != 3) return;
                nArray[2] = var_short_arr_D[5];
                return;
            }
            nArray[1] = var_byte_M != 3 && var_byte_Q != 3 ? var_short_arr_D[6] : (var_byte_M == 3 && var_byte_Q != 3 ? var_short_arr_D[7] : (var_byte_M != 3 && var_byte_Q == 3 ? var_short_arr_D[8] : var_short_arr_D[9]));
            if (var_byte_O != 3 && var_byte_S != 3) {
                nArray[2] = var_short_arr_D[14];
                return;
            }
            if (var_byte_O == 3 && var_byte_S != 3) {
                nArray[2] = var_short_arr_D[15];
                return;
            }
            if (var_byte_O != 3 && var_byte_S == 3) {
                nArray[2] = var_short_arr_D[16];
                return;
            }
            nArray[2] = var_short_arr_D[17];
            return;
        }
        if (var_byte_N != 3) {
            nArray[1] = var_byte_O != 3 && var_byte_S != 3 ? var_short_arr_D[34] : (var_byte_O == 3 && var_byte_S != 3 ? var_short_arr_D[35] : (var_byte_O != 3 && var_byte_S == 3 ? var_short_arr_D[36] : var_short_arr_D[37]));
            if (var_byte_M != 3 && var_byte_Q != 3) {
                nArray[2] = var_short_arr_D[42];
                return;
            }
            if (var_byte_M == 3 && var_byte_Q != 3) {
                nArray[2] = var_short_arr_D[43];
                return;
            }
            if (var_byte_M != 3 && var_byte_Q == 3) {
                nArray[2] = var_short_arr_D[44];
                return;
            }
            nArray[2] = var_short_arr_D[45];
            return;
        }
        nArray[1] = var_byte_M != 3 && var_byte_O != 3 ? var_short_arr_D[38] : (var_byte_M == 3 && var_byte_O != 3 ? var_short_arr_D[39] : (var_byte_M != 3 && var_byte_O == 3 ? var_short_arr_D[40] : var_short_arr_D[41]));
        if (var_byte_Q != 3 && var_byte_S != 3) {
            nArray[2] = var_short_arr_D[46];
            return;
        }
        if (var_byte_Q == 3 && var_byte_S != 3) {
            nArray[2] = var_short_arr_D[47];
            return;
        }
        if (var_byte_Q != 3 && var_byte_S == 3) {
            nArray[2] = var_short_arr_D[48];
            return;
        }
        nArray[2] = var_short_arr_D[49];
    }
public static byte byte_a(int n2, int n3) {
        int n4 = n2 / var_int_W;
        int n5 = n3 / var_int_W;
        if (n4 < 0 || n5 < 0 || n4 >= var_short_E || n5 >= var_short_F) {
            return 0;
        }
        int n6 = n2 % var_int_W;
        int n7 = n3 % var_int_W;
        var_short_r = (short)(n4 * var_int_W);
        var_short_s = (short)(n5 * var_int_W);
        if (n7 < var_short_V) {
            if (n6 < var_short_V) {
                return (byte)(var_byte_arr_arr_b[n4][n5] >> 6 & 3);
            }
            if (n6 < var_short_W) {
                var_short_r = (short)(var_short_r + var_short_U);
                return (byte)(var_byte_arr_arr_b[n4][n5] >> 4 & 3);
            }
            var_short_r = (short)(var_short_r + var_int_W);
            if (n4 < var_short_E - 1) {
                return (byte)(var_byte_arr_arr_b[n4 + 1][n5] >> 6 & 3);
            }
            return 0;
        }
        if (n7 < var_short_W) {
            var_short_s = (short)(var_short_s + var_short_U);
            if (n6 < var_short_V) {
                return (byte)(var_byte_arr_arr_b[n4][n5] >> 2 & 3);
            }
            if (n6 < var_short_W) {
                var_short_r = (short)(var_short_r + var_short_U);
                return (byte)(var_byte_arr_arr_b[n4][n5] & 3);
            }
            var_short_r = (short)(var_short_r + var_int_W);
            if (n4 < var_short_E - 1) {
                return (byte)(var_byte_arr_arr_b[n4 + 1][n5] >> 2 & 3);
            }
            return 0;
        }
        var_short_s = (short)(var_short_s + var_int_W);
        if (n6 < var_short_V) {
            if (n5 < var_short_F - 1) {
                return (byte)(var_byte_arr_arr_b[n4][n5 + 1] >> 6 & 3);
            }
            return 0;
        }
        if (n6 < var_short_W) {
            var_short_r = (short)(var_short_r + var_short_U);
            if (n5 < var_short_F - 1) {
                return (byte)(var_byte_arr_arr_b[n4][n5 + 1] >> 4 & 3);
            }
            return 0;
        }
        var_short_r = (short)(var_short_r + var_int_W);
        if (n5 < var_short_F - 1 && n4 < var_short_E - 1) {
            return (byte)(var_byte_arr_arr_b[n4 + 1][n5 + 1] >> 6 & 3);
        }
        return 0;
    }
static String hex(byte[] bytes){StringBuilder s=new StringBuilder();for(byte b:bytes)s.append(String.format("%02X",b&255));return s.toString();}
public static void main(String[] args)throws Exception{
DataInputStream in=new DataInputStream(new FileInputStream(args[0]));var_short_E=in.readUnsignedByte();var_short_F=in.readUnsignedShort();
var_byte_arr_arr_b=new byte[var_short_E][var_short_F];for(int x=0;x<var_short_E;x++)in.readFully(var_byte_arr_arr_b[x]);in.close();
ByteArrayOutputStream buffer=new ByteArrayOutputStream();DataOutputStream out=new DataOutputStream(buffer);
for(int y=0;y<var_short_F-1;y++)for(int x=0;x<var_short_E-1;x++){int[] tile=new int[3];a(x,y,tile);for(int n:tile)out.writeInt(n);}
System.out.println("tiles "+hex(MessageDigest.getInstance("SHA-256").digest(buffer.toByteArray())));
buffer.reset();for(int y=0;y<2376;y+=3)for(int x=0;x<1176;x+=3)out.writeByte(byte_a(x,y));
System.out.println("depth "+hex(MessageDigest.getInstance("SHA-256").digest(buffer.toByteArray())));
}}
