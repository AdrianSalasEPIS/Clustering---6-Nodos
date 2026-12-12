(function(){
'use strict';
var $=function(s,e){return (e||document).querySelector(s)},$$=function(s,e){return [].slice.call((e||document).querySelectorAll(s))};
var R=document.documentElement.dataset.raiz||'';
var plano=function(t){return t.toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g,'')};
function nuevo(t,c,x){var e=document.createElement(t);if(c)e.className=c;if(x!=null)e.textContent=x;return e}
function copiar(t,b){var a=b.textContent,fin=function(ok){b.textContent=ok?'Copiado':'No se pudo copiar';setTimeout(function(){b.textContent=a},1600)};
 navigator.clipboard?navigator.clipboard.writeText(t).then(function(){fin(1)},function(){fin(0)}):fin(0)}
function ventana(id,h){var d=nuevo('dialog');d.id=id;d.innerHTML=h;document.body.appendChild(d);
 d.addEventListener('click',function(e){if(e.target===d||e.target.closest('.cerrar'))d.close()});return d}
function leer(u){return fetch(u).then(function(r){if(!r.ok)throw 0;return r.arrayBuffer()}).then(function(b){var v=new Uint8Array(b);
 if(v[0]===255&&v[1]===254)return new TextDecoder('utf-16le').decode(b);
 try{return new TextDecoder('utf-8',{fatal:true}).decode(b)}catch(e){return new TextDecoder('windows-1252').decode(b)}})}

/* tema */
$('#tema').addEventListener('click',function(){var o=document.documentElement.dataset.tema!=='oscuro';document.documentElement.dataset.tema=o?'oscuro':'claro';try{localStorage.tema=o?'oscuro':'claro'}catch(e){}});

/* lector de PDF y registros */
var lec=ventana('lector','<div class="h"><b></b><a class="b op" target="_blank" rel="noopener">Abrir en otra pestaña</a><button class="b cerrar">Cerrar</button></div><div class="cu"></div>');
lec.addEventListener('close',function(){$('.cu',lec).textContent=''});
function csv(t){return t.trim().split(/\r?\n/).filter(function(l){return l[0]!=='#'}).map(function(l){var s=(l.match(/;/g)||[]).length>(l.match(/,/g)||[]).length?';':',',o=[],c='',q=0;for(var i=0;i<l.length;i++){if(l[i]==='"')q=!q;else if(l[i]===s&&!q){o.push(c);c=''}else c+=l[i]}o.push(c);return o})}
document.addEventListener('click',function(e){
 var a=e.target.closest('a[data-leer]');if(!a||e.ctrlKey||e.metaKey||e.shiftKey)return;
 var pdf=/\.pdf$/i.test(a.pathname);if(pdf&&innerWidth<760)return;
 e.preventDefault();$('.h b',lec).textContent=a.dataset.leer;$('.op',lec).href=a.href;var c=$('.cu',lec);c.textContent='';
 if(pdf){var f=nuevo('iframe');f.src=a.href;f.title=a.dataset.leer;c.appendChild(f)}
 else{c.appendChild(nuevo('pre','','Cargando…'));leer(a.href).then(function(t){c.textContent='';
  if(/\.csv$/i.test(a.pathname)){var f=csv(t),tb=nuevo('table'),h=nuevo('thead'),r=nuevo('tr'),b=nuevo('tbody');f[0].forEach(function(x){r.appendChild(nuevo('th','',x))});h.appendChild(r);tb.appendChild(h);
   f.slice(1,1201).forEach(function(l){var r=nuevo('tr');l.forEach(function(x){r.appendChild(nuevo('td','m',x))});b.appendChild(r)});tb.appendChild(b);c.appendChild(tb)}
  else{c.appendChild(nuevo('pre','',t.slice(0,150000)+(t.length>150000?'\n\n(Se muestra el inicio. Abra el archivo completo en otra pestaña.)':'')))}
 }).catch(function(){c.textContent='';c.appendChild(nuevo('pre','','No se pudo cargar aquí. Use «Abrir en otra pestaña».'))})}
 lec.showModal()});

/* galeria */
var fo=ventana('foto','<div class="h"><b></b><span class="m"></span><button class="b" data-d="-1">Anterior</button><button class="b" data-d="1">Siguiente</button><button class="b cerrar">Cerrar</button></div><div class="cu"><img alt=""></div>'),lista=[],pos=0;
function ver(n){pos=(n+lista.length)%lista.length;var b=lista[pos];$('img',fo).src=b.dataset.img;$('img',fo).alt=b.dataset.t;$('.h b',fo).textContent=b.dataset.t;$('.m',fo).textContent=(pos+1)+' / '+lista.length;$$('[data-d]',fo).forEach(function(x){x.hidden=lista.length<2})}
document.addEventListener('click',function(e){var b=e.target.closest('button[data-img]');if(b){var g=b.closest('[data-gal]');lista=g?$$('button[data-img]',g).filter(function(x){return x.offsetParent}):[b];ver(lista.indexOf(b));fo.showModal()}
 var d=e.target.closest('#foto [data-d]');if(d)ver(pos+ +d.dataset.d)});
fo.addEventListener('keydown',function(e){if(e.key==='ArrowRight')ver(pos+1);if(e.key==='ArrowLeft')ver(pos-1)});
$$('.filtros').forEach(function(f){f.addEventListener('click',function(e){var b=e.target.closest('button');if(!b)return;$$('button',f).forEach(function(x){x.setAttribute('aria-pressed',x===b)});
 $$('#galeria figure').forEach(function(g){g.hidden=b.dataset.f!=='todas'&&g.dataset.c!==b.dataset.f})})});

/* buscador */
var bu=ventana('busca','<input type="search" placeholder="Buscar un documento, prueba, captura o tema" aria-label="Buscar en el sitio"><ul></ul><p class="gris"></p>'),en=$('input',bu),sel=0;
function pinta(){var q=plano(en.value).split(/\s+/).filter(Boolean),u=$('ul',bu);u.textContent='';sel=0;
 var r=(window.INDICE||[]).filter(function(x){var t=plano(x[0]+' '+x[1]+' '+(x[3]||''));return q.length?q.every(function(w){return t.indexOf(w)>=0}):x[1]==='Página'}).slice(0,12);
 r.forEach(function(x,i){var l=nuevo('li'),a=nuevo('a',i?'':'sel');a.href=R+x[2];a.appendChild(document.createTextNode(x[0]));a.appendChild(nuevo('span','',x[1]));if(/\.(pdf|txt)$/.test(x[2]))a.dataset.leer=x[0];a.addEventListener('click',function(){bu.close()});l.appendChild(a);u.appendChild(l)});
 $('p',bu).textContent=r.length?'':'Sin resultados. Pruebe con otra palabra, por ejemplo «VPN» o «respaldo».'}
function abre(){en.value='';pinta();bu.showModal();en.focus()}
$('#btn-busca').addEventListener('click',abre);en.addEventListener('input',pinta);
en.addEventListener('keydown',function(e){var a=$$('ul a',bu);if(e.key==='Enter'&&a[sel]){e.preventDefault();a[sel].click()}if(e.key==='ArrowDown'||e.key==='ArrowUp'){e.preventDefault();if(!a.length)return;a[sel].classList.remove('sel');sel=(sel+(e.key==='ArrowDown'?1:-1)+a.length)%a.length;a[sel].classList.add('sel');a[sel].scrollIntoView({block:'nearest'})}});
document.addEventListener('keydown',function(e){if((e.ctrlKey||e.metaKey)&&e.key.toLowerCase()==='k'){e.preventDefault();if(!document.querySelector('dialog[open]'))abre()}});

/* tablero */
var tb=$('#tablero');if(tb){
 var N={1:['Archivos',2,'26,4 y 28,0',26.6],2:['Trámite',3,'38,0 y 46,2',40.7],3:['Base de datos',4,'38,5 y 67,9',47.3],4:['Intranet',5,'28,2 y 81,8',28.3],5:['DHCP',6,'32,6 y 35,3',32.6],6:['Impresión',1,'38,9 y 41,7',40.1]};
 var nodo=function(i){return $('[data-n="'+i+'"]',tb)},serv={},caido=0,tarea=0,reloj=$('.r',tb),msg=$('.tab-p p',tb),rein=$('.tab-p button',tb),lento=matchMedia('(prefers-reduced-motion:reduce)').matches;
 for(var i=1;i<7;i++)serv[i]=$('.serv span',nodo(i));
 var inicial=msg.textContent;
 var mueve=function(s,d){var a=s.getBoundingClientRect();$('.serv',d).appendChild(s);var b=s.getBoundingClientRect();if(!lento&&s.animate)s.animate([{transform:'translate('+(a.left-b.left)+'px,'+(a.top-b.top)+'px)'},{transform:'none'}],{duration:600,easing:'cubic-bezier(.2,.8,.2,1)'})};
 var normal=function(){cancelAnimationFrame(tarea);for(var i=1;i<7;i++){var n=nodo(i);n.classList.remove('off','rec');n.setAttribute('aria-pressed','false');$('.e',n).textContent='En servicio';if(serv[i].parentNode!==$('.serv',n))mueve(serv[i],n);serv[i].classList.remove('mov')}caido=0;reloj.textContent='';msg.textContent=inicial;rein.hidden=true;$('#votos').textContent='7 de 7'};
 var cae=function(i){if(caido)normal();caido=i;var d=N[i],n=nodo(i),r=nodo(d[1]);n.classList.add('off');n.setAttribute('aria-pressed','true');$('.e',n).textContent='Sin energía';$('#votos').textContent='6 de 7';serv[i].classList.add('mov');rein.hidden=false;
  msg.textContent='NODO'+i+' se apagó. El clúster detecta la falla y busca otro nodo.';var t0=performance.now(),dur=lento?1:2600;
  var paso=function(t){var k=Math.min(1,(t-t0)/dur);reloj.textContent=(d[3]*k).toFixed(1).replace('.',',')+' s';if(k<1){tarea=requestAnimationFrame(paso);return}
   mueve(serv[i],r);r.classList.add('rec');$('.e',r).textContent='Atiende dos servicios';msg.textContent=d[0]+' ya funciona en NODO'+d[1]+'. En las pruebas reales tardó entre '+d[2]+' segundos.'};tarea=requestAnimationFrame(paso)};
 tb.addEventListener('click',function(e){var n=e.target.closest('[data-n]');if(n){+n.dataset.n===caido?normal():cae(+n.dataset.n)}else if(e.target===rein)normal()})}

/* pruebas */
var pr=$$('.pdet');if(pr.length){var ir=function(){var h=decodeURIComponent(location.hash.slice(1)),x=pr.filter(function(p){return p.id===h})[0];var el=x||pr[0];pr.forEach(function(p){p.hidden=p!==el});$$('.pru nav a').forEach(function(a){a.hash==='#'+el.id?a.setAttribute('aria-current','true'):a.removeAttribute('aria-current')});if(x)$('#pruebas').scrollIntoView()};addEventListener('hashchange',ir);ir()}

/* codigo */
var vi=$('#visor');if(vi){var texto='';var abrir=function(b){$$('.cod nav button').forEach(function(x){x===b?x.setAttribute('aria-current','true'):x.removeAttribute('aria-current')});var p=b.dataset.p;$('header b',vi).textContent=p.split('/').pop();$('header a',vi).href='https://github.com/AdrianSalasEPIS/Clustering---6-Nodos/blob/main/'+p;var c=$('pre',vi);c.textContent='';c.appendChild(nuevo('div','','Cargando…'));
 leer(R+p).then(function(t){texto=t;c.textContent='';c.scrollTop=0;t.replace(/\s+$/,'').split(/\r?\n/).forEach(function(l){c.appendChild(nuevo('div',/^\s*(#|\/\/|--|'|<!--)/.test(l)?'k':'',l))})}).catch(function(){c.textContent='';c.appendChild(nuevo('div','','No se pudo cargar. Use «Ver en GitHub».'))});try{history.replaceState(null,'','#'+b.textContent)}catch(e){}};
 $('.cod nav').addEventListener('click',function(e){var b=e.target.closest('button');if(b)abrir(b)});$('header button',vi).addEventListener('click',function(){copiar(texto,this)});
 var ini=decodeURIComponent(location.hash.slice(1));abrir($$('.cod nav button').filter(function(b){return b.textContent===ini})[0]||$('.cod nav button'))}

/* referencias */
var q=$('#q');if(q){var f=$$('.refs li');q.addEventListener('input',function(){var v=plano(q.value),c=0;f.forEach(function(r){var s=plano($('p',r).textContent).indexOf(v)>=0;r.hidden=!s;if(s)c++});$('#cuenta').textContent=c+(c===1?' documento':' documentos')})}
document.addEventListener('click',function(e){var b=e.target.closest('.cita');if(b)copiar($('p',b.closest('li')).textContent.trim(),b)});
})();
