/** Shared theme behavior, with settings supplied by a project overlay. */
import project from './project.js';


export default {
  defaultTheme: 'dark',
  iconLinks: project.iconLinks ?? [],

  /** Load project styling and synchronize all sticky offsets with the header. */
  start() {
    // The native template can reapply an old saved light or automatic setting
    // after startup. Enforce dark at the attribute boundary without modifying
    // shared localStorage preferences used by other sites on the same host.
    const root = document.documentElement;
    const enforceDark = () => {
      if (root.getAttribute('data-bs-theme') !== 'dark') {
        root.setAttribute('data-bs-theme', 'dark');
      }
    };

    enforceDark();
    new MutationObserver(enforceDark).observe(root, {
      attributes: true, attributeFilter: ['data-bs-theme'],
    });

    // Resolve assets relative to this module so nested pages and repository
    // subpaths work without assuming deployment at the domain root.
    const stylesheet = document.createElement('link');
    stylesheet.rel = 'stylesheet';
    stylesheet.href = new URL('./project.css', import.meta.url).href;
    document.head.append(stylesheet);

    const logo = document.querySelector('header #logo');
    const brand = document.querySelector('header .navbar-brand');

    if (logo) {
      logo.alt = brand?.textContent.trim() ? '' : project.logoAlt ?? 'Documentation home';
    }

    // Modern assumes a 60px header in its sticky rails. Observe its actual
    // height because wrapping titles, font loading, zoom, and mobile expansion
    // can change the geometry after startup. CSS shares this measurement.
    const header = document.querySelector('body > header');

    if (header) {
      const updateHeaderHeight = () => {
        document.documentElement.style.setProperty(
          '--dd-header-height', `${header.getBoundingClientRect().height}px`,
        );
      };

      updateHeaderHeight();
      new ResizeObserver(updateHeaderHeight).observe(header);
    }
  },
};
