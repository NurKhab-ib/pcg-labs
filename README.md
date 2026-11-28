# 🗺 PCG Labs: No-name Maze Game

## 🪶 Features

* **Maze Generation**
* **Shortest path finding**
* **Potato ACO**: there are some potatoes and they are struggling to find the exit
* **Music generation**: that's why I am keeping the project, so more about this below

## 💨 Music

* is created in real time while playing
* the main motive is written as a simple string, by default: `E4 1, E4 1, A4 1, A4 1, E4 1, E4 1, A4 1, A4 1, E4 1, E4 1, A4 1, A4 1, E4 1, F4 1, G4 1, A4 1, E4 1` *(improvised this on guitar while trying to find a different melody 🤪)*
* 3 methods:
  * **Markov Chain:** chooses the next note, chord and rhythm by probability, the motive plays once at the start and then influences the new melody, the music is free and changes more (esp on high tension)
  * **Formal Grammar:** uses rules to build the song from parts, the motive returns many times (but may be in different variants: original, moved up/down, inverted, shortened, faster), the music has a clear structure and is easy to recognize
  * **Hybrid:** uses both methods - the grammar decides the structure, and Markov chains create chords, new melody parts and new endings; the motive is still easy to recognize, but the music has even more variety.
* instruments: `Lead` (plays motive), `Bass`, `Pad` (chords to support the motive), `Shaker`, `Bubna` (i. e. tambourine)
* the tension grows when nearer to the exit (tempo limits by default: `40-120 BPM`)

## 🕹 Controls 

* `WASD` - what could this be
* `H` - draw the shortest path to the exit
* `Space` - pause/resume potato colony
* `O` - try to create the obstacle
* `G` - manual camera shake (just for fun)
* `T` - switch music generation method

> this readme is not ai-generated!!
