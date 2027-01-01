# How a computer House judges a position

A computer House that looks ahead plays its plans on for two turns and then asks `Rules/Prospect.cs` how likely it is to win from there. `Look` turns a position into some numbers for each House (their names stand in `Prospect.Names`), and a small net makes one number of them. What the net has learned stands in `Rules/Prospect.Numbers.cs`, and `net.py` writes that file.

## When it has to learn again

- After every change in `Prospect.Names` or in what `Look` writes for a name. If the meaning of a number changes, change its name too: the check "The numbers of the outlook belong to what it looks at" compares only the names.
- After great changes in the rules or in the balance. It keeps working after small ones.

The numbers 34 (`one`: this House is still alive) and those from 55 on (the match as a whole) have a fixed place, because `net.py` and `Prospect.cs` look for them there.

## How it learns again

All commands run in the main folder of the game. The net needs Python with numpy.

1. Make positions, each with eight plans that are played on several times. 2,000 matches give about 300,000 rows (280 MB) and take about 10 minutes on 6 threads:

       dotnet run --project Tests -c Release -- deep file=deep1.bin n=2000 threads=6

   `from=30000000` gives other matches, so several files can be made one after the other. With `play=60` some Houses in these matches look ahead themselves, which gives positions such as they come up in strong play. Mix both kinds.

2. Learn, and look at the last line of the report. `plans r` says how well it tells the plans of one position apart, which is what counts. The first line says what a perfect judge would reach and what the present numbers reach:

       python tools/prospect/net.py deep1.bin deep2.bin out=Rules/Prospect.Numbers.cs

3. Check it. The first command must be fine, the others say whether the House has really become stronger. Compare with the same commands before the change:

       dotnet run --project Tests -c Release -- rivals
       dotnet run --project Tests -c Release -- gain maps=m3,c4 n=400
       dotnet run --project Tests -c Release -- arena maps=m3,c4 n=400 rivals=keen

The files with positions are large and do not belong into the repository.
