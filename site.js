// what the popup says about each gamemode: name, picture, what the picture shows, about, what you do, players
const modes = {
  sandbox: ['Sandbox', 'play-sandbox', 'The player drives a green tractor between rows of grapes', 'All of Bjärred is open, and nobody tells you what to do.', ['Drive cars, tractors, scooters and boats', 'Take odd jobs, earn kronor and spend them', 'Start missions from the phone, like Mooseageddon and The Ultimate Update', 'Go to lessons, or stay out until El Silbón starts to whistle'], 'Alone or with friends'],
  story: ['Story', 'play-story', 'El Silbón with a glowing face stands in the dark school in front of the player', 'The school is closed, and El Silbón walks the corridors. Steal the test answers and get out again.', ['Listen: a loud whistle means he is far away, a quiet one means he is close', 'Choose Easy, Medium or Hard: 3, 5 or 8 test answers', 'Get back to the bus stop before the night is over', 'Finish it to open Chapter II, The Sack, and then Chapter III, The Last Name'], 'Alone'],
  simon: ['Save Simon', 'play-simon', 'Krampus with his horns and a lantern in the basement, close to the player', 'El Silbón threw Simon down the basement stairs and locked the door. Get him out.', ['Find the four torn pieces of the note and solve them to open the safe', 'Go down in the dark and find the fuses for the light', 'Get past the steam and the lock with four signs to reach the cage', 'Stay away from Krampus. You have three lives'], 'Alone'],
  survival: ['Survival', 'play-survival', 'The player in a classroom with a meter for nerves in the corner', 'Five days at a Swedish school, with three lessons a day and very bad nerves.', ['Be on time, sit down and take the tests', 'Eat lunch and keep your nerves up', 'Skip class and Emilye comes to fetch you', 'Six remarks and you are suspended. Reach the weekend to win'], 'Alone'],
  christmas: ['Christmas', 'play-christmas', 'A big Christmas tree in the school, with the player and old Marie beside it', 'It is the night before Christmas Eve, and Krampus has stolen eight presents.', ['Find the presents and carry them to the tree before midnight', 'Listen for his bells. No bells, no Krampus', 'Throw a snowball at him and he has to sit down for a while', 'If he takes you, you wake up in his cellar and have to sneak out'], 'Alone'],
  julafton: ['Christmas Eve', 'play-julafton', 'A red house in the snow with a snowman and lights in the garden', 'Everybody is at your house, and your favourite cousin Viktor is hiding somewhere.', ['Talk to ten relatives. Every answer has four choices', 'Do them favours to get clues', 'Keep the mood up. If it reaches zero, the evening is lost', 'It is different every time you play'], 'Alone'],
  bryggan: ['Långa bryggan', 'play-bryggan', 'People on the beach in front of the long pier', 'A sunny winter day on the long pier in Bjärred. Four degrees in the water.', ['Meet the bathers on the beach and out on the pier', 'Walk to the bath house, and see the bridge to Denmark', 'Turn on EVIL ROBOT in the options, and press T to tear off your skin', 'Then press J, and six enemy robots come for you'], 'Alone'],
  'm-sandbox': ['Sandbox together', 'multi-sandbox', '', 'The whole town, with everybody in it.', ['Write the same room name as your friends', 'Drive together, one at the wheel and one with the radio', 'Do missions and jobs as a team', 'Build ramps, and clear them away when it gets silly'], 'Two or more. Everybody needs the same version'],
  'm-hide': ['Hide and seek', 'multi-hide', '', 'One seeks and the rest hide.', ['You get 35 seconds to hide while the seeker cannot look', 'The seeker points at you and clicks to find you', 'Everybody who is found helps to look for the others', 'Stay hidden for four minutes to win'], 'Two or more. Everybody needs the same version'],
  'm-props': ['Prop hunt', 'multi-props', '', 'Hide and seek, but you are a thing.', ['Press R to change what you are', 'Stand still where that thing would stand', 'A seeker who guesses wrong has to wait a moment', 'Not found after four minutes? Then you win'], 'Two or more. Everybody needs the same version'],
  'm-tag': ['Free roam and tag', 'multi-free', '', 'Go wherever you like, or play tag.', ['Free roam has no rules and no clock', 'In tag, touch somebody to make them IT', 'A round is three minutes', 'The one who was IT the longest loses'], 'Two or more. Everybody needs the same version']
};
const $ = id => document.getElementById(id), box = $('mode'), names = Object.keys(modes);
let at = 0;
function show(name) {
  at = names.indexOf(name);
  const [title, pic, alt, about, list, players] = modes[name];
  $('mode-pic').src = 'img/' + pic + '.webp'; $('mode-pic').alt = alt;
  $('mode-name').textContent = title; $('mode-about').textContent = about; $('mode-players').textContent = 'Players: ' + players;
  $('mode-list').replaceChildren(...list.map(t => { const li = document.createElement('li'); li.textContent = t; return li; }));
  box.classList.toggle('square', pic.startsWith('multi'));
  if (!box.open) box.showModal();
  box.scrollTop = 0;
}
const turn = by => show(names[(at + by + names.length) % names.length]);
document.querySelectorAll('[data-mode]').forEach(b => b.addEventListener('click', () => show(b.dataset.mode)));
$('mode-back').addEventListener('click', () => turn(-1)); $('mode-next').addEventListener('click', () => turn(1));
box.addEventListener('keydown', e => { if (e.key === 'ArrowLeft') turn(-1); else if (e.key === 'ArrowRight') turn(1); });

const steps = $('steps').cloneNode(true); steps.removeAttribute('id'); $('install-steps').append(steps);
document.querySelectorAll('[data-get]').forEach(a => a.addEventListener('click', () => $('install').showModal()));   // the link itself starts the download

document.querySelectorAll('dialog').forEach(d => d.addEventListener('click', e => { if (e.target === d || e.target.closest('[data-close]')) d.close(); }));
