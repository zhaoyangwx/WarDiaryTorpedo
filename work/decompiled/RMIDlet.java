/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  javax.microedition.midlet.MIDlet
 *  javax.microedition.midlet.MIDletStateChangeException
 */
import javax.microedition.midlet.MIDlet;
import javax.microedition.midlet.MIDletStateChangeException;

public class RMIDlet
extends MIDlet {
    public final void startApp() throws MIDletStateChangeException {
        if (j.var_javax_microedition_midlet_MIDlet_a == null) {
            j.var_javax_microedition_midlet_MIDlet_a = this;
            j.void_a(1);
            return;
        }
        j.void_a(3);
    }

    public final void pauseApp() {
        j.void_a(2);
        this.notifyPaused();
    }

    public final void destroyApp(boolean bl) throws MIDletStateChangeException {
        j.void_a();
    }
}

