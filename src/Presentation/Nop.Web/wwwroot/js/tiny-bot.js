(() => {
  'use strict';
  document.querySelectorAll('.tw-bot').forEach(root => {
    const strings = JSON.parse(root.dataset.strings);
    const launcher = root.querySelector('.tw-bot__launcher');
    const hint = root.querySelector('.tw-bot__welcome');
    const panel = root.querySelector('.tw-bot__panel');
    const log = root.querySelector('.tw-bot__messages');
    const starters = root.querySelector('.tw-bot__starters');
    const form = root.querySelector('.tw-bot__form');
    const input = form.querySelector('input');
    const token = root.querySelector('input[name="__RequestVerificationToken"]').value;
    let history = [];
    let recentIds = [];
    let pending = null;
    let actionPending = false;
    let labels = strings;

    function message(role, text, rtl) {
      const bubble = document.createElement('div');
      bubble.className = 'tw-bot__message tw-bot__message--' + role;
      bubble.dir = typeof rtl === 'boolean' ? (rtl ? 'rtl' : 'ltr') : 'auto';
      bubble.textContent = text;
      log.append(bubble);
      log.scrollTop = log.scrollHeight;
      return bubble;
    }

    function localUrl(value) {
      if (!value) return null;
      try {
        const url = new URL(value, window.location.href);
        return url.origin === window.location.origin ? url.href : null;
      } catch (_) { return null; }
    }

    function link(label, href, parent) {
      const url = localUrl(href);
      if (!url || !label) return;
      const a = document.createElement('a');
      a.className = 'tw-bot__link';
      a.href = url;
      a.textContent = label;
      parent.append(a);
    }

    function links(items, rtl) {
      if (!Array.isArray(items) || !items.length) return;
      const group = document.createElement('div');
      group.className = 'tw-bot__links';
      group.dir = rtl ? 'rtl' : 'ltr';
      items.forEach(item => link(item.label, item.url, group));
      if (group.childElementCount) log.append(group);
    }

    function refreshStoreCounters(data) {
      if (!window.AjaxCart || !window.jQuery) return;
      const cart = window.AjaxCart;
      const $ = window.jQuery;
      if (data.updatetopcartsectionhtml) $(cart.topcartselector).html(data.updatetopcartsectionhtml);
      if (data.updatetopwishlistsectionhtml) $(cart.topwishlistselector).html(data.updatetopwishlistsectionhtml);
      if (data.updateflyoutcartsectionhtml) $(cart.flyoutcartselector).replaceWith(data.updateflyoutcartsectionhtml);
    }

    async function storeAction(item, type, button, rtl) {
      if (actionPending) return false;
      const url = localUrl(type === 'cart' ? item.cartUrl : item.wishlistUrl);
      if (!url) {
        if (type === 'cart' && item.loginUrl) {
          message('assistant', labels.LoginNeeded);
          links([{ label: labels.SignIn, url: item.loginUrl }, { label: labels.Register, url: item.registerUrl }], rtl);
        } else {
          message('assistant', labels.ActionFailed);
          links([{ label: labels.Continue, url: item.url }], rtl);
        }
        return false;
      }
      actionPending = true;
      if (button) button.disabled = true;
      try {
        const response = await fetch(url, {
          method: 'POST',
          headers: { 'Content-Type': 'application/x-www-form-urlencoded;charset=UTF-8' },
          body: new URLSearchParams({ __RequestVerificationToken: token })
        });
        if (!response.ok) throw new Error('store action');
        const data = await response.json();
        const listUrl = localUrl(type === 'cart' ? item.cartPageUrl : item.wishlistPageUrl);
        const redirect = localUrl(data.redirect);
        if (data.success === true || (redirect && redirect === listUrl)) {
          refreshStoreCounters(data);
          message('assistant', item.name + ' · ' + (type === 'cart' ? labels.AddedCart : labels.AddedWishlist), rtl);
          links(type === 'cart'
            ? [{ label: labels.CartPage, url: item.cartPageUrl }, { label: labels.Checkout, url: item.checkoutUrl }]
            : [{ label: labels.WishlistPage, url: item.wishlistPageUrl }], rtl);
          return true;
        } else {
          message('assistant', labels.ActionFailed, rtl);
          links([{ label: labels.Continue, url: redirect || item.url }], rtl);
          return false;
        }
      } catch (_) {
        message('assistant', labels.ActionUncertain);
        links([{ label: labels.Continue, url: item.url }], rtl);
        return false;
      } finally {
        actionPending = false;
      }
    }

    function cards(items, rtl) {
      if (!Array.isArray(items) || !items.length) return;
      const group = document.createElement('div');
      group.className = 'tw-bot__cards';
      group.dir = rtl ? 'rtl' : 'ltr';
      for (const item of items) {
        const href = localUrl(item.url);
        if (!href || !item.name) continue;
        const card = document.createElement('article');
        card.className = 'tw-bot__card';
        const productLink = document.createElement('a');
        productLink.href = href;
        if (item.image) {
          const img = document.createElement('img');
          img.src = item.image;
          img.alt = item.name;
          img.loading = 'lazy';
          productLink.append(img);
        }
        const name = document.createElement('strong');
        name.textContent = item.name;
        productLink.append(name);
        card.append(productLink);
        if (item.price) {
          const price = document.createElement('span');
          price.textContent = item.price;
          card.append(price);
        }
        const availability = document.createElement('small');
        const statuses = { available: 'Available', outofstock: 'OutOfStock', backorder: 'Backorder', preorder: 'Preorder' };
        availability.textContent = labels[statuses[item.availability]] || '';
        card.append(availability);
        for (const [type, key, allowed] of [
          ['cart', 'AddCart', item.canCart || (item.loginUrl && item.availability !== 'outofstock')],
          ['wishlist', 'AddWishlist', item.canWishlist]
        ]) {
          if (!allowed) continue;
          const button = document.createElement('button');
          button.type = 'button';
          button.className = 'tw-bot__card-action';
          button.textContent = labels[key];
          const cardLabels = labels;
          button.addEventListener('click', () => {
            labels = cardLabels;
            storeAction(item, type, button, rtl);
          });
          card.append(button);
        }
        group.append(card);
      }
      if (group.childElementCount) log.append(group);
      log.scrollTop = log.scrollHeight;
    }

    function reset() {
      history = [];
      recentIds = [];
      labels = strings;
      log.replaceChildren();
      starters.replaceChildren();
      message('assistant', strings.Welcome);
      for (const key of ['Room', 'Budget', 'Furniture', 'Food']) {
        const button = document.createElement('button');
        button.type = 'button';
        button.textContent = strings[key];
        button.addEventListener('click', () => send(strings[key]));
        starters.append(button);
      }
      starters.hidden = false;
    }

    const seenKey = 'tiny-world-bot-welcome-v2';
    function seen() {
      try { return sessionStorage.getItem(seenKey) === '1'; } catch (_) { return false; }
    }
    function dismissHint() {
      hint.hidden = true;
      try { sessionStorage.setItem(seenKey, '1'); } catch (_) { /* storage may be unavailable */ }
    }
    function show() {
      dismissHint();
      panel.hidden = false;
      launcher.setAttribute('aria-expanded', 'true');
      input.focus();
    }
    function hide(clear) {
      panel.hidden = true;
      launcher.setAttribute('aria-expanded', 'false');
      if (clear) {
        if (pending) pending.abort();
        reset();
        input.value = '';
      }
      launcher.focus();
    }

    async function send(value) {
      const text = value.trim();
      if (!text || pending || actionPending) return;
      input.value = '';
      starters.hidden = true;
      message('user', text);
      const waiting = document.createElement('div');
      waiting.className = 'tw-bot__message tw-bot__message--assistant';
      waiting.textContent = labels.Thinking;
      log.append(waiting);
      pending = new AbortController();
      const current = pending;
      form.querySelector('button').disabled = true;
      try {
        const response = await fetch(root.dataset.chatUrl, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
          body: JSON.stringify({ message: text, history, recentProductIds: recentIds }),
          signal: current.signal
        });
        const data = await response.json();
        if (current.signal.aborted) return;
        waiting.remove();
        if (!response.ok) {
          message('assistant', data.error || labels.Unavailable);
          input.value = text;
          return;
        }
        labels = data.labels || strings;
        const answer = message('assistant', data.message, data.rtl);
        if (data.source === 'gemini' || data.source === 'fallback') {
          const source = document.createElement('small');
          source.className = 'tw-bot__source';
          source.textContent = data.source === 'gemini' ? labels.AiSuggestion : labels.StoreSuggestion;
          answer.append(source);
        }
        links(data.links, data.rtl);
        cards(data.cards, data.rtl);
        if (data.cards && data.cards.length) recentIds = data.cards.map(p => p.id).slice(0, 4);
        history.push({ role: 'user', text }, { role: 'assistant', text: data.message });
        history = history.slice(-6);
        if (data.action && Array.isArray(data.cards)) {
          for (const [index, item] of data.cards.entries()) {
            if (!await storeAction(item, data.action, null, data.rtl)) {
              if (index < data.cards.length - 1) message('assistant', labels.ActionsStopped, data.rtl);
              break;
            }
          }
        }
      } catch (_) {
        if (!current.signal.aborted) {
          waiting.remove();
          message('assistant', labels.Unavailable);
          input.value = text;
        }
      } finally {
        if (pending === current) pending = null;
        form.querySelector('button').disabled = false;
      }
    }

    launcher.addEventListener('click', () => panel.hidden ? show() : hide(false));
    hint.querySelector('.tw-bot__welcome-open').addEventListener('click', show);
    hint.querySelector('.tw-bot__welcome-dismiss').addEventListener('click', dismissHint);
    root.querySelector('.tw-bot__minimize').addEventListener('click', () => hide(false));
    root.querySelector('.tw-bot__close').addEventListener('click', () => hide(true));
    root.addEventListener('keydown', event => {
      if (event.key === 'Escape' && !panel.hidden) hide(false);
    });
    form.addEventListener('submit', event => { event.preventDefault(); send(input.value); });
    reset();
    const newVisit = !document.referrer || new URL(document.referrer).origin !== window.location.origin;
    if (newVisit || !seen()) window.setTimeout(() => {
      if (panel.hidden) {
        hint.hidden = false;
        try { sessionStorage.setItem(seenKey, '1'); } catch (_) { /* storage may be unavailable */ }
      }
    }, 900);
  });
})();
