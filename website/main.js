/* AIZEN website motion plan (matches SPEC.md)
   On load:   the hero headline's two lines rise in, then the lead, buttons, chips; the cockpit screenshot rises last.
   On scroll: each section's header and grid come in once. The request-flow and voice-pipeline steps light up
              one after another, 220 ms apart, so the order of the steps reads.
   On input:  CSS only (hover lift on buttons and cards, kit focus rings). The nav gains a border once scrolled.
   Reduced motion: nothing moves; every step is lit; the page is the finished state. */
import { reducedMotion, inView, signal } from './kit/motion-core.js';
import { reveal, staggerIn } from './kit/reveal.js';

// The nav border: a sentinel at the top of the page.
const nav = document.getElementById('nav');
const sentinel = document.createElement('div');
sentinel.style.cssText = 'position:absolute;top:0;left:0;width:1px;height:8px;pointer-events:none';
document.body.prepend(sentinel);
new IntersectionObserver(([e]) => nav.classList.toggle('stuck', !e.isIntersecting)).observe(sentinel);

if (reducedMotion() || !('animate' in Element.prototype)) {
  signal('reduced');
} else {
  // One planned entrance for the hero.
  const lines = [...document.querySelectorAll('.h1-brand, .h1-line')];
  staggerIn(lines, { y: '0.5em', duration: 900, each: 140 });
  staggerIn([...document.querySelectorAll('.hero .lead, .hero .cta, .hero .chips')], { y: '14px', duration: 700, each: 90, delay: 260 });
  const shot = document.querySelector('.hero-shot');
  shot.animate([{ opacity: 0, transform: 'translate3d(0,28px,0) scale(.985)' }, { opacity: 1, transform: 'none' }],
    { duration: 1100, delay: 220, easing: 'cubic-bezier(.16,.84,.24,1)', fill: 'backwards' });

  // Section headers and single blocks.
  reveal('[data-reveal]', { y: 22, duration: 700 });
  // Grids: the children arrive together, in order.
  document.querySelectorAll('[data-reveal-group]').forEach((g) => reveal([...g.children], { group: g, y: 20, duration: 650, stagger: 80 }));

  // The flows light up step by step.
  document.querySelectorAll('[data-flow]').forEach((flow) => {
    flow.classList.add('armed');
    inView(flow, () => {
      [...flow.children].forEach((step, i) => setTimeout(() => step.classList.add('lit'), 150 + i * 220));
    }, { amount: 0.35 });
  });

  signal('ready');
}
