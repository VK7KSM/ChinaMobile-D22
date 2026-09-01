package net.elfradio.d22keyboard;

final class KeyboardModel {
    enum Action { TEXT, SHIFT, MODE, DELETE, ENTER, SPACE }

    static final class Key {
        final String label;
        final String shiftedLabel;
        final Action action;
        final int widthUnits;

        Key(String label, Action action) {
            this(label, label, action, 1);
        }

        Key(String label, String shiftedLabel, Action action) {
            this(label, shiftedLabel, action, 1);
        }

        Key(String label, String shiftedLabel, Action action, int widthUnits) {
            this.label = label;
            this.shiftedLabel = shiftedLabel;
            this.action = action;
            this.widthUnits = widthUnits;
        }
    }

    static final class Result {
        final Action action;
        final String text;

        Result(Action action, String text) {
            this.action = action;
            this.text = text;
        }
    }

    private static final Key[][] LETTERS = {
            {special("Shift", Action.SHIFT), letter("a"), letter("b"), letter("c"),
                    letter("d"), letter("e"), letter("f"), special("Del", Action.DELETE)},
            {letter("g"), letter("h"), letter("i"), letter("j"), letter("k"),
                    letter("l"), letter("m"), letter("n")},
            {letter("o"), letter("p"), letter("q"), letter("r"), letter("s"),
                    letter("t"), letter("u")},
            {letter("v"), letter("w"), letter("x"), letter("y"), letter("z"),
                    text("@"), text("/")},
            {text("."), text("-"), wideSpecial("Space", Action.SPACE, 3),
                    special("OK", Action.ENTER), special("123", Action.MODE)}
    };

    private static final Key[][] SYMBOLS = {
            {text("1"), text("2"), text("3"), text("4"), text("5"), text("6"),
                    special("Del", Action.DELETE)},
            {text("7"), text("8"), text("9"), text("0"), text("_"), text(","), text(":")},
            {text("?"), text("#"), text("*"), text("$"), text("!"), text("("), text(")")},
            {text("+"), text("="), text("["), text("]"), text("{"), text("}"), text("%")},
            {text("&"), text("^"), wideSpecial("Space", Action.SPACE, 3), text("\\"),
                    special("ABC", Action.MODE)}
    };

    private boolean symbols;
    private boolean shifted;
    private int row;
    private int column;

    KeyboardModel() {
        reset(false);
    }

    void reset(boolean useSymbols) {
        symbols = useSymbols;
        shifted = false;
        row = useSymbols ? 0 : 0;
        column = useSymbols ? 0 : 1;
    }

    int rowCount() {
        return layout().length;
    }

    int columnCount(int targetRow) {
        return layout()[targetRow].length;
    }

    int rowWidth(int targetRow) {
        int width = 0;
        for (Key key : layout()[targetRow]) width += key.widthUnits;
        return width;
    }

    int selectedRow() {
        return row;
    }

    int selectedColumn() {
        return column;
    }

    Key keyAt(int targetRow, int targetColumn) {
        return layout()[targetRow][targetColumn];
    }

    String displayLabel(int targetRow, int targetColumn) {
        Key key = keyAt(targetRow, targetColumn);
        return shifted ? key.shiftedLabel : key.label;
    }

    void move(int horizontal, int vertical) {
        if (vertical != 0) {
            row = wrap(row + vertical, rowCount());
            column = Math.min(column, columnCount(row) - 1);
        }
        if (horizontal != 0) {
            column = wrap(column + horizontal, columnCount(row));
        }
    }

    Result activate() {
        Key key = keyAt(row, column);
        if (key.action == Action.SHIFT) {
            shifted = !shifted;
            return new Result(Action.SHIFT, "");
        }
        if (key.action == Action.MODE) {
            symbols = !symbols;
            shifted = false;
            row = symbols ? 0 : 0;
            column = symbols ? 0 : 1;
            return new Result(Action.MODE, "");
        }
        String value = shifted ? key.shiftedLabel : key.label;
        return new Result(key.action, key.action == Action.TEXT ? value : "");
    }

    private Key[][] layout() {
        return symbols ? SYMBOLS : LETTERS;
    }

    private static Key letter(String value) {
        return new Key(value, value.toUpperCase(), Action.TEXT);
    }

    private static Key text(String value) {
        return new Key(value, Action.TEXT);
    }

    private static Key special(String label, Action action) {
        return new Key(label, action);
    }

    private static Key wideSpecial(String label, Action action, int widthUnits) {
        return new Key(label, label, action, widthUnits);
    }

    private static int wrap(int value, int size) {
        int result = value % size;
        return result < 0 ? result + size : result;
    }
}
