package net.elfradio.d22keyboard;

import static org.junit.Assert.assertEquals;

import org.junit.Test;

public final class KeyboardModelTest {
    @Test
    public void lettersStartOnA() {
        KeyboardModel model = new KeyboardModel();
        assertEquals(0, model.selectedRow());
        assertEquals(1, model.selectedColumn());
        assertEquals("a", model.displayLabel(0, 1));
    }

    @Test
    public void movementWrapsAtEveryEdge() {
        KeyboardModel model = new KeyboardModel();
        model.move(-2, 0);
        assertEquals(7, model.selectedColumn());
        model.move(0, -1);
        assertEquals(4, model.selectedRow());
        model.move(1, 0);
        assertEquals(0, model.selectedColumn());
        model.move(0, 1);
        assertEquals(0, model.selectedRow());
    }

    @Test
    public void shiftAndModeKeepUsefulSelection() {
        KeyboardModel model = new KeyboardModel();
        model.move(-1, 0);
        assertEquals(KeyboardModel.Action.SHIFT, model.activate().action);
        assertEquals("A", model.displayLabel(0, 1));
        model.move(0, -1);
        model.move(-1, 0);
        assertEquals(KeyboardModel.Action.MODE, model.activate().action);
        assertEquals("1", model.displayLabel(0, 0));
    }

    @Test
    public void requestedKeysHaveStablePositionsAndWidths() {
        KeyboardModel model = new KeyboardModel();
        assertEquals(8, model.rowWidth(0));
        assertEquals(KeyboardModel.Action.DELETE, model.keyAt(0, 7).action);
        assertEquals(3, model.keyAt(4, 2).widthUnits);
        assertEquals(KeyboardModel.Action.ENTER, model.keyAt(4, 3).action);
        assertEquals(KeyboardModel.Action.MODE, model.keyAt(4, 4).action);

        model.reset(true);
        assertEquals(KeyboardModel.Action.DELETE, model.keyAt(0, 6).action);
        assertEquals(3, model.keyAt(4, 2).widthUnits);
        assertEquals(KeyboardModel.Action.MODE, model.keyAt(4, 4).action);
    }

    @Test
    public void lettersAreAlphabeticalAndSymbolsFollowRequestedOrder() {
        KeyboardModel model = new KeyboardModel();
        assertEquals("a", model.displayLabel(0, 1));
        assertEquals("f", model.displayLabel(0, 6));
        assertEquals("g", model.displayLabel(1, 0));
        assertEquals("n", model.displayLabel(1, 7));
        assertEquals("o", model.displayLabel(2, 0));
        assertEquals("u", model.displayLabel(2, 6));
        assertEquals("v", model.displayLabel(3, 0));
        assertEquals("z", model.displayLabel(3, 4));
        assertEquals("@", model.displayLabel(3, 5));
        assertEquals("/", model.displayLabel(3, 6));
        assertEquals(".", model.displayLabel(4, 0));
        assertEquals("-", model.displayLabel(4, 1));

        model.reset(true);
        assertEquals("0", model.displayLabel(1, 3));
        assertEquals("_", model.displayLabel(1, 4));
        assertEquals(",", model.displayLabel(1, 5));
        assertEquals(":", model.displayLabel(1, 6));
        assertEquals("?", model.displayLabel(2, 0));
        assertEquals("#", model.displayLabel(2, 1));
        assertEquals("*", model.displayLabel(2, 2));
        assertEquals("$", model.displayLabel(2, 3));
    }
}
