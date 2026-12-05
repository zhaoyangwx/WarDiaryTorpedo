/*
 * Decompiled with CFR 0.152.
 * 
 * Could not load the following classes:
 *  emulator.Emulator
 *  emulator.custom.h
 *  emulator.media.amr.a
 *  javax.microedition.media.Control
 *  javax.microedition.media.Manager
 *  javax.microedition.media.MediaException
 *  javax.microedition.media.Player
 *  javax.microedition.media.PlayerListener
 *  javax.microedition.media.TimeBase
 *  javax.microedition.media.control.MIDIControlImpl
 *  javax.microedition.media.control.ToneControlImpl
 *  javax.microedition.media.control.VolumeControlImpl
 */
package javax.microedition.media;

import emulator.Emulator;
import emulator.custom.h;
import emulator.media.amr.a;
import java.io.ByteArrayInputStream;
import java.io.IOException;
import java.io.InputStream;
import java.util.Enumeration;
import java.util.Vector;
import javax.microedition.media.Control;
import javax.microedition.media.Manager;
import javax.microedition.media.MediaException;
import javax.microedition.media.Player;
import javax.microedition.media.PlayerListener;
import javax.microedition.media.TimeBase;
import javax.microedition.media.control.MIDIControlImpl;
import javax.microedition.media.control.ToneControlImpl;
import javax.microedition.media.control.VolumeControlImpl;
import javax.sound.midi.MetaEventListener;
import javax.sound.midi.MetaMessage;
import javax.sound.midi.MidiChannel;
import javax.sound.midi.MidiSystem;
import javax.sound.midi.Sequence;
import javax.sound.midi.Sequencer;
import javax.sound.midi.Synthesizer;
import javax.sound.sampled.AudioFormat;
import javax.sound.sampled.AudioInputStream;
import javax.sound.sampled.AudioSystem;
import javax.sound.sampled.Clip;
import javax.sound.sampled.DataLine;
import javax.sound.sampled.FloatControl;
import javax.sound.sampled.Line;
import javax.sound.sampled.LineEvent;
import javax.sound.sampled.LineListener;

/*
 * Duplicate member names - consider using --renamedupmembers true
 */
public class PlayerImpl
implements Player,
Runnable,
LineListener,
MetaEventListener {
    Object a;
    Thread a;
    Sequencer a;
    Synthesizer a;
    MidiChannel[] a;
    boolean a;
    boolean b;
    private int a;
    private String a;
    private Vector a;
    Control a;
    Control b;
    Control c;
    Control[] a;
    TimeBase a;
    public int loopCount;
    public int dataLen;
    static Class a;

    public PlayerImpl(InputStream inputStream, String string) throws IOException {
        this.a = string;
        this.loopCount = 1;
        this.dataLen = inputStream.available();
        if (string.equalsIgnoreCase("audio/amr")) {
            this.a(inputStream);
        } else if (string.equalsIgnoreCase("audio/x-wav") || string.equalsIgnoreCase("audio/wav")) {
            this.b(inputStream);
        } else if (string.equalsIgnoreCase("audio/x-midi") || string.equalsIgnoreCase("audio/midi")) {
            this.c(inputStream);
        } else {
            try {
                this.c(inputStream);
            }
            catch (Exception exception) {
                try {
                    this.b(inputStream);
                }
                catch (Exception exception2) {
                    try {
                        this.a(inputStream);
                    }
                    catch (Exception exception3) {
                        Emulator.getEmulator().getLogStream().println("*** unsupported sound format ***");
                        this.a = null;
                    }
                }
            }
        }
        this.a = 100;
        this.setLevel(100);
        this.a = new Vector();
        this.a = Manager.getSystemTimeBase();
    }

    private void a(InputStream inputStream) throws IOException {
        try {
            byte[] byArray = emulator.media.amr.a.a((byte[])h.a((InputStream)inputStream));
            if (byArray == null) {
                throw new MediaException("Cannot parse AMR data");
            }
            AudioFormat audioFormat = new AudioFormat(AudioFormat.Encoding.PCM_SIGNED, 8000.0f, 16, 1, 2, 8000.0f, false);
            AudioInputStream audioInputStream = new AudioInputStream(new ByteArrayInputStream(byArray), audioFormat, -1L);
            DataLine.Info info = new DataLine.Info(a == null ? (a = PlayerImpl.class$("javax.sound.sampled.Clip")) : a, audioFormat);
            Clip clip = (Clip)AudioSystem.getLine(info);
            clip.addLineListener(this);
            clip.open(audioInputStream);
            this.a = clip;
        }
        catch (Exception exception) {
            this.a = null;
            throw new IOException("AMR realize error!");
        }
        this.b = new ToneControlImpl();
        this.c = new VolumeControlImpl((Object)this);
        this.a = new Control[]{this.b, this.c};
    }

    private void b(InputStream inputStream) throws IOException {
        try {
            this.a = AudioSystem.getAudioInputStream(inputStream);
        }
        catch (Exception exception) {
            this.a = null;
            throw new IOException("WAV realize error!");
        }
        try {
            Object object;
            AudioInputStream audioInputStream = (AudioInputStream)this.a;
            Object object2 = audioInputStream.getFormat();
            if (((AudioFormat)object2).getEncoding() == AudioFormat.Encoding.ULAW || ((AudioFormat)object2).getEncoding() == AudioFormat.Encoding.ALAW) {
                object = new AudioFormat(AudioFormat.Encoding.PCM_SIGNED, ((AudioFormat)object2).getSampleRate(), ((AudioFormat)object2).getSampleSizeInBits() * 2, ((AudioFormat)object2).getChannels(), ((AudioFormat)object2).getFrameSize() * 2, ((AudioFormat)object2).getFrameRate(), true);
                audioInputStream = AudioSystem.getAudioInputStream((AudioFormat)object, audioInputStream);
                object2 = object;
            }
            object = new DataLine.Info(a == null ? (a = PlayerImpl.class$("javax.sound.sampled.Clip")) : a, audioInputStream.getFormat(), (int)audioInputStream.getFrameLength() * ((AudioFormat)object2).getFrameSize());
            Clip clip = (Clip)AudioSystem.getLine((Line.Info)object);
            clip.addLineListener(this);
            clip.open(audioInputStream);
            this.a = clip;
        }
        catch (Exception exception) {
            this.a = null;
            throw new IOException();
        }
        this.b = new ToneControlImpl();
        this.c = new VolumeControlImpl((Object)this);
        this.a = new Control[]{this.b, this.c};
    }

    private void c(InputStream inputStream) throws IOException {
        try {
            this.a = MidiSystem.getSequence(inputStream);
        }
        catch (Exception exception) {
            this.a = null;
        }
        try {
            this.a = MidiSystem.getSequencer();
            if (this.a instanceof Synthesizer) {
                this.a = (Synthesizer)((Object)this.a);
                this.a = this.a.getChannels();
            }
        }
        catch (Exception exception) {
            this.a = null;
            throw new IOException();
        }
        this.a.addMetaEventListener(this);
        try {
            this.a.open();
            if (this.a != null) {
                this.a.setSequence((Sequence)this.a);
            }
        }
        catch (Exception exception) {
            this.a = null;
            throw new IOException();
        }
        this.a = new MIDIControlImpl();
        this.b = new ToneControlImpl();
        this.c = new VolumeControlImpl((Object)this);
        this.a = new Control[]{this.b, this.c, this.a};
    }

    public void addPlayerListener(PlayerListener playerListener) throws IllegalStateException {
        if (this.a == 0) {
            throw new IllegalStateException();
        }
        if (playerListener != null) {
            this.a.add(playerListener);
        }
    }

    public void removePlayerListener(PlayerListener playerListener) throws IllegalStateException {
        if (this.a == 0) {
            throw new IllegalStateException();
        }
        if (playerListener != null) {
            this.a.remove(playerListener);
        }
    }

    protected void notifyListeners(String string, Object object) {
        Enumeration enumeration = this.a.elements();
        while (enumeration.hasMoreElements()) {
            PlayerListener playerListener = (PlayerListener)enumeration.nextElement();
            playerListener.playerUpdate((Player)this, string, object);
        }
    }

    public void close() {
        if (this.a != null) {
            try {
                this.stop();
            }
            catch (Exception exception) {}
        }
        if (this.a instanceof Sequence) {
            this.a.close();
        }
        this.a = null;
        this.a = 0;
        this.notifyListeners("closed", null);
    }

    public void deallocate() throws IllegalStateException {
        block9: {
            int n;
            block8: {
                PlayerImpl playerImpl;
                block7: {
                    if (this.a == 0) {
                        throw new IllegalStateException();
                    }
                    if (this.a == 400) {
                        try {
                            this.stop();
                            return;
                        }
                        catch (MediaException mediaException) {
                            return;
                        }
                    }
                    if (this.a != 300) break block7;
                    playerImpl = this;
                    n = 200;
                    break block8;
                }
                if (this.a != 200) break block9;
                playerImpl = this;
                n = 100;
            }
            playerImpl.a = n;
        }
    }

    public String getContentType() {
        return this.a;
    }

    public long getDuration() {
        double d;
        block4: {
            double d2;
            block3: {
                block2: {
                    d = 0.0;
                    if (!(this.a instanceof Sequence)) break block2;
                    d2 = (double)((Sequence)this.a).getMicrosecondLength() / 1000000.0;
                    break block3;
                }
                if (!(this.a instanceof Clip)) break block4;
                Clip clip = (Clip)this.a;
                d2 = (float)clip.getBufferSize() / ((float)clip.getFormat().getFrameSize() * clip.getFormat().getFrameRate());
            }
            d = d2;
        }
        return (long)(d * 1000000.0);
    }

    public long getMediaTime() {
        if (this.a instanceof Clip) {
            return ((Clip)this.a).getFramePosition();
        }
        if (this.a instanceof Sequence) {
            return this.a.getMicrosecondPosition() / 1000L;
        }
        return 0L;
    }

    public long setMediaTime(long l) {
        long l2 = 0L;
        if (this.a instanceof Clip) {
            l2 = ((Clip)this.a).getFramePosition();
            if (l < l2) {
                l2 = l;
            }
            ((Clip)this.a).setFramePosition((int)l);
        } else if (this.a instanceof Sequence) {
            l2 = ((Sequence)this.a).getMicrosecondLength();
            if (l * 1000L < l2) {
                l2 = l * 1000L;
            }
            this.a.setMicrosecondPosition(l2);
        }
        return l2;
    }

    public int getState() {
        return this.a;
    }

    public void prefetch() throws IllegalStateException, MediaException {
        block6: {
            block5: {
                block4: {
                    if (this.a == 0) {
                        throw new IllegalStateException();
                    }
                    if (this.a != 100) break block4;
                    this.realize();
                    break block5;
                }
                if (this.a != 200) break block6;
            }
            this.a = 300;
        }
    }

    public void realize() throws IllegalStateException, MediaException {
        if (this.a == 0) {
            throw new IllegalStateException();
        }
        if (this.a == 100) {
            this.a = 200;
        }
    }

    public void setLoopCount(int n) {
        if (n == 0) {
            throw new IllegalArgumentException();
        }
        this.loopCount = n;
    }

    public void start() throws IllegalStateException, MediaException {
        if (this.a == 0) {
            throw new IllegalStateException();
        }
        if (this.a != 400) {
            this.a = new Thread(this);
            this.a.start();
            this.a = 400;
            this.notifyListeners("started", new Long(0L));
        }
    }

    public void stop() throws IllegalStateException, MediaException {
        if (this.a == 0) {
            throw new IllegalStateException();
        }
        if (this.a != null) {
            Thread thread = this.a;
            this.a = null;
            while (thread.isAlive()) {
            }
        }
    }

    public Control getControl(String string) {
        if (string.indexOf("VolumeControl") != -1) {
            return this.c;
        }
        if (string.indexOf("ToneControl") != -1) {
            return this.b;
        }
        if (string.indexOf("MIDIControl") != -1) {
            return this.a;
        }
        return null;
    }

    public Control[] getControls() {
        return this.a;
    }

    public void run() {
        Long l;
        String string;
        PlayerImpl playerImpl;
        int n = this.loopCount;
        do {
            this.b = false;
            this.a = false;
            if (this.a instanceof Sequence && this.a != null) {
                this.a.start();
                while (!this.a && this.a != null) {
                    try {
                        Thread.sleep(99L);
                        continue;
                    }
                    catch (Exception exception) {}
                    break;
                }
                this.a.stop();
            } else if (this.a instanceof Clip && this.a != null) {
                Clip clip = (Clip)this.a;
                clip.start();
                while (!this.b && this.a != null) {
                    try {
                        Thread.sleep(99L);
                        continue;
                    }
                    catch (Exception exception) {}
                    break;
                }
                clip.stop();
            }
            this.setMediaTime(0L);
            if (n <= 0) continue;
            --n;
        } while (this.a != null && n != 0);
        this.a = null;
        this.a = 300;
        if (this.b || this.a) {
            playerImpl = this;
            string = "endOfMedia";
            l = new Long(0L);
        } else {
            playerImpl = this;
            string = "stopped";
            l = new Long(0L);
        }
        playerImpl.notifyListeners(string, l);
        if (this.a instanceof Sequence) {
            this.a.close();
        }
    }

    public void update(LineEvent lineEvent) {
        if (lineEvent.getType() == LineEvent.Type.STOP) {
            this.b = true;
        }
    }

    public void meta(MetaMessage metaMessage) {
        if (metaMessage.getType() == 47) {
            this.a = true;
        }
    }

    public void setLevel(int n) {
        double d = (double)n / 100.0;
        if (this.a instanceof Clip) {
            try {
                Clip clip = (Clip)this.a;
                FloatControl floatControl = (FloatControl)clip.getControl(FloatControl.Type.MASTER_GAIN);
                float f = (float)(Math.log(d == 0.0 ? 1.0E-4 : d) / Math.log(10.0) * 20.0);
                floatControl.setValue(f);
                return;
            }
            catch (Exception exception) {
                return;
            }
        }
        if (this.a instanceof Sequence) {
            try {
                for (int i = 0; i < this.a.length; ++i) {
                    this.a[i].controlChange(7, (int)(d * 127.0));
                }
                return;
            }
            catch (Exception exception) {}
        }
    }

    public TimeBase getTimeBase() {
        if (this.a == 100 || this.a == 0) {
            throw new IllegalStateException();
        }
        return this.a;
    }

    public void setTimeBase(TimeBase timeBase) throws MediaException {
        if (this.a == 100 || this.a == 400 || this.a == 0) {
            throw new IllegalStateException();
        }
        throw new MediaException("TimeBase can't be set on this player.");
    }

    static Class class$(String string) {
        try {
            return Class.forName(string);
        }
        catch (ClassNotFoundException classNotFoundException) {
            throw new NoClassDefFoundError(classNotFoundException.getMessage());
        }
    }
}
